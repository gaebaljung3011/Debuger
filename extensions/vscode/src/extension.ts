import * as v from "vscode";
import {Runtime,NodeLaunch} from "./runtime";
import {isAbsolute,normalize} from "node:path";
import {Socket} from "node:net";
import {Tracker,finding} from "./tracker";

export function activate(context:v.ExtensionContext){
    const tracks=new Map<string,Tracker>();
    const closed=new Map<string,number>();
    let socket:Socket|undefined, connected=false, stopped=false, replaying=false;
    const config=()=>v.workspace.getConfiguration("kkamangi");
    const now=()=>performance.now();
    const key=(u:v.Uri)=>JSON.stringify([v.workspace.getWorkspaceFolder(u)?.uri.toString(),u.toString()]);
    const send=(line:string)=>{
        if(!connected||!socket||replaying)return;
        if(socket.writableLength>1024*1024){socket.destroy();return;}
        socket.write(line+"\n");
    };
    let moth=false;
    const runtime=new Runtime(send,()=>1000*config().get("reopen",30));
    const local=(path:string)=>normalize(path).toLowerCase();
    const nodes=new Map<string,NodeLaunch>();
    const factory:v.DebugAdapterTrackerFactory={
        createDebugAdapterTracker(session){
            let launch=session;
            while(launch.parentSession&&!launch.configuration.program)launch=launch.parentSession;
            const program=launch.configuration.program;
            if(launch.configuration.request!=="launch"||launch.configuration.noDebug||
               typeof program!=="string"||!isAbsolute(program)||!config().get("runtime",true))return;
            const target=local(program);
            const doc=v.workspace.textDocuments.find(d=>d.uri.scheme==="file"&&local(d.uri.fsPath)===target);
            if(!doc||doc.isDirty)return;
            const run=runtime.start(target,doc.version);
            const child=session!==launch;
            const node=["node","pwa-node"].includes(launch.type)&&(launch.configuration.console??"internalConsole")==="internalConsole";
            if(node&&!child)nodes.set(launch.id,new NodeLaunch());
            const group=nodes.get(launch.id);
            let terminated=false;
            return {
                onWillReceiveMessage(m){
                    if(m.type==="request"&&["disconnect","terminate","restart"].includes(m.command)){
                        run.cancelled=true;
                        if(!terminated)group?.cancel();
                    }
                },
                onDidSendMessage(m){
                    if(!moth||!connected||doc.isClosed||m.type!=="event")return;
                    if(m.event==="terminated")terminated=true;
                    const outcome=group?.event(child,m.event,m.body);
                    if(outcome==="failure")runtime.exception(run,doc.version);
                    if(outcome==="clean")runtime.exit(run,0,doc.isDirty?-1:doc.version);
                    if(m.event==="stopped"&&m.body?.reason==="exception")runtime.exception(run,doc.version);
                    if(m.event==="exited")runtime.exit(run,m.body?.exitCode,doc.isDirty?-1:doc.version);
                }
            };
        }
    };
    function scan(doc:v.TextDocument,fresh:boolean){
        if(!connected||doc.isClosed||!["file","untitled"].includes(doc.uri.scheme))return;
        const id=key(doc.uri);
        closed.delete(id);
        let tracker=tracks.get(id);
        const c=config();
        if(!tracker){
            tracker=new Tracker({appear:c.get("appear",2),resolve:c.get("resolve",5),reopen:c.get("reopen",30)},send);
            tracks.set(id,tracker);
        }
        if(!fresh&&tracker.rows.some(e=>e.edited&&e.status!=="resolved"))return;
        const items=v.languages.getDiagnostics(doc.uri)
            .filter(d=>d.severity===v.DiagnosticSeverity.Error||(d.severity===v.DiagnosticSeverity.Warning&&c.get("warnings",false)))
            .map(d=>finding(d.source??"",String(typeof d.code==="object"?d.code.value:d.code??""),d.message,d.severity,
                doc.offsetAt(d.range.start),doc.offsetAt(d.range.end)));
        tracker.update(items,now(),fresh);
    }
    function suspend(){for(const t of tracks.values())t.suspend(now());}
    function reset(){runtime.reset();suspend();tracks.clear();closed.clear();v.workspace.textDocuments.forEach(d=>scan(d,false));}
    function connect(){
        if(stopped||socket)return;
        const s=socket=new Socket();
        s.on("error",()=>s.destroy());
        s.on("data",(chunk:Buffer)=>{
            if(!moth&&chunk[0]===77){moth=true;send(config().get("runtime",true)?"runtimeOn":"runtimeOff");runtime.replay();}
        });
        s.once("close",()=>{moth=false;runtime.disconnect();connected=false;socket=undefined;suspend();});
        s.connect("\\\\.\\pipe\\Debugger.Companion.6"+(context.extensionMode===v.ExtensionMode.Test?".Review":""),()=>{
            connected=true;last=now();
            send("hello6");
            replaying=true;
            v.workspace.textDocuments.forEach(d=>scan(d,false));
            replaying=false;
            for(const [id,t] of tracks)if(!closed.has(id))t.replay();
        });
    }
    context.subscriptions.push(
        ...["debugpy","python","pwa-node","node"].map(type=>v.debug.registerDebugAdapterTrackerFactory(type,factory)),
        v.debug.onDidTerminateDebugSession(session=>nodes.delete(session.id)),
        v.languages.onDidChangeDiagnostics(event=>{
            const affected=new Set(event.uris.map(u=>u.toString()));
            const docs=v.workspace.textDocuments.filter(d=>affected.has(d.uri.toString()));
            const resetLikely=docs.filter(d=>tracks.get(key(d.uri))?.rows.some(e=>e.status!=="resolved")&&
                !v.languages.getDiagnostics(d.uri).length).length>1;
            if(resetLikely)suspend();
            docs.forEach(d=>scan(d,!resetLikely));
        }),
        v.workspace.onDidChangeTextDocument(e=>{
            if(e.contentChanges.length)tracks.get(key(e.document.uri))?.edit([...e.contentChanges],now());
        }),
        v.workspace.onDidSaveTextDocument(d=>scan(d,false)),
        v.workspace.onDidOpenTextDocument(d=>scan(d,false)),
        v.workspace.onDidCloseTextDocument(d=>{
            if(d.uri.scheme==="file")runtime.close(local(d.uri.fsPath));
            const id=key(d.uri);
            tracks.get(id)?.suspend(now());
            if(tracks.has(id))closed.set(id,now()+1000*config().get("reopen",30));
        }),
        v.workspace.onDidRenameFiles(reset),
        v.workspace.onDidChangeWorkspaceFolders(reset),
        v.workspace.onDidChangeConfiguration(e=>{if(e.affectsConfiguration("kkamangi")){reset();if(moth)send(config().get("runtime",true)?"runtimeOn":"runtimeOff");}})
    );
    let last=now();
    const tick=setInterval(()=>{
        const t=now();
        for(const [id,until] of closed)if(t>=until){tracks.delete(id);closed.delete(id);}
        if(!connected)return;
        if(t-last>3000){suspend();v.workspace.textDocuments.forEach(d=>scan(d,false));}
        last=t;
        for(const d of v.workspace.textDocuments){
            const tr=tracks.get(key(d.uri));
            if(!tr)continue;
            if(tr.rows.some(r=>r.status==="pending"||r.status==="checking"))scan(d,false);
            tr.tick(t);
        }
    },200);
    const retry=setInterval(()=>{runtime.expire();if(connected)send("ping");else connect();},1500);
    context.subscriptions.push({dispose(){
        stopped=true;clearInterval(tick);clearInterval(retry);
        suspend();socket?.destroy();tracks.clear();
    }});
    connect();
}
