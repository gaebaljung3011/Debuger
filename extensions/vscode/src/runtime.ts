import {randomUUID} from "node:crypto";

type Incident = {id:string, revision:number, resolvedAt?:number};
export type Attempt = {epoch:number,target:string, revision:number, prior?:Incident, failed:boolean, cancelled:boolean, ended:boolean};

// One incident per launch target. No exception text, stack, source or output.
export class Runtime {
    private issues = new Map<string,Incident>();
    private epoch=0;
    constructor(private send:(line:string)=>void, private reopenMs:()=>number){}
    private emit(issue:Incident,status:string){this.send([issue.id,status,6].join(" "));}
    start(target:string,revision:number){
        return {target,revision,prior:this.issues.get(target),failed:false,cancelled:false,ended:false,epoch:this.epoch};
    }
    exception(run:Attempt,revision:number){
        if(run.epoch!==this.epoch||run.cancelled||run.ended||run.failed)return;
        run.failed=true;
        const previous=this.issues.get(run.target);
        const recent=previous?.resolvedAt!==undefined && performance.now()-previous.resolvedAt<this.reopenMs();
        if(!previous && this.issues.size>=1000)return;
        const issue={id:previous && (previous.resolvedAt===undefined||recent)?previous.id:randomUUID(),revision};
        this.issues.set(run.target,issue);
        if(!previous||previous.resolvedAt!==undefined)this.emit(issue,recent?"reopened":"active");
    }
    exit(run:Attempt,code:unknown,current:number){
        if(run.ended)return;
        run.ended=true;
        const issue=this.issues.get(run.target);
        if(!issue||issue!==run.prior||issue.resolvedAt!==undefined||run.epoch!==this.epoch||
           run.failed||run.cancelled||code!==0||current!==run.revision||run.revision<=issue.revision)return;
        issue.resolvedAt=performance.now();
        this.emit(issue,"checking");
        this.emit(issue,"resolved");
    }
    close(target:string){
        const issue=this.issues.get(target);
        if(issue&&issue.resolvedAt===undefined)this.emit(issue,"suspended");
        this.issues.delete(target);
    }
    reset(){for(const key of this.issues.keys())this.close(key);this.epoch++;}
    disconnect(){this.epoch++;}
    replay(){for(const item of this.issues.values())if(item.resolvedAt===undefined)this.emit(item,"active");}
    expire(){
        for(const [key,item] of this.issues)if(item.resolvedAt!==undefined&&performance.now()-item.resolvedAt>=this.reopenMs())this.issues.delete(key);
    }
}

// js-debug uses a launcher and a child adapter. A "terminated" event by
// itself is not proof that the program ran, or even started.
export class NodeLaunch {
    private started=false;
    private ended=false;
    private stderr=false;
    private located=false;
    private nonzero=false;
    private cancelled=false;
    cancel(){this.cancelled=true;}
    event(child:boolean,event:string,body:any):"failure"|"clean"|undefined{
        if(this.cancelled)return;
        if(child&&event==="thread"){
            if(body?.reason==="started")this.started=true;
            if(body?.reason==="exited"&&this.started)this.ended=true;
        }
        if(event==="output"&&body?.category==="stderr"){
            this.stderr=true;
            if(child&&body.source&&body.line>0&&body.variablesReference!==undefined)this.located=true;
            // Only the launcher's fixed status line, never the debuggee's output.
            if(!child&&typeof body.output==="string"&&/^Process exited with code [1-9]\d*\s*$/.test(body.output))this.nonzero=true;
        }
        if(!child&&event==="terminated"&&!body?.restart&&this.ended){
            if(this.located&&this.nonzero)return "failure";
            if(!this.stderr)return "clean";
        }
    }
}
