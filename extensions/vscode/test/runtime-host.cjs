const v=require('vscode'),fs=require('node:fs'),path=require('node:path');
exports.run=async()=>{
 const root=v.workspace.workspaceFolders[0].uri.fsPath,dir=path.dirname(root);
 if(path.basename(root)!=='runtime-fixture'||!['py','js','ts'].includes(path.basename(dir)))throw Error('test fixture required');
 const lang=path.basename(dir), python=lang==='py';
 const program=path.join(root,'bug.'+lang);
 const note=s=>fs.appendFileSync(path.join(dir,'runtime-result.txt'),s+'\n');
 const proof=()=>!fs.existsSync(path.join(dir,'code-review.txt'))?'':fs.readFileSync(path.join(dir,'code-review.txt'),'utf8');
 const wait=async(fn,id,n=220)=>{for(let i=0;i<n;i++){if(fn())return;await new Promise(r=>setTimeout(r,100))}note('timeout '+id);throw Error(id)};
 const doc=await v.workspace.openTextDocument(v.Uri.file(program));
 const ed=await v.window.showTextDocument(doc);
 await v.extensions.getExtension('gaebaljung.debugger-companion').activate();
 const config={name:'Runtime QA',request:'launch',type:python?'debugpy':'pwa-node',program,console:'internalConsole',...(python?{python:process.env.QA_PYTHON,justMyCode:true}:{runtimeExecutable:process.env.QA_NODE,skipFiles:['<node_internals>/**']})};
 const reg=v.debug.registerDebugAdapterTrackerFactory('*',{createDebugAdapterTracker(s){
    note('session '+s.type+' program='+!!s.configuration.program+' parent='+!!s.parentSession);
    return {onDidSendMessage(m){
      if(m.event==='thread') note('thread '+m.body.reason);
      if(m.type==='event'&&['stopped','exited','terminated'].includes(m.event))note(s.type+' '+m.event+' '+(m.body?.reason??m.body?.exitCode??''));
    },onWillReceiveMessage(m){if(['disconnect','terminate'].includes(m.command))note(s.type+' '+m.command)}}
 }});
 const launch=async()=>{if(!await v.debug.startDebugging(v.workspace.workspaceFolders[0],{...config}))throw Error('launch failed')};
 await wait(()=>proof().includes('connected'),'connection');
 await launch();
 await wait(()=>proof().includes('captured')&&proof().split('active Moth').length>=3,'capture');
 if(v.debug.activeDebugSession)await v.debug.stopDebugging();
 await wait(()=>!v.debug.activeDebugSession,'stop');
 await new Promise(r=>setTimeout(r,700));
 if(proof().includes('resolved'))throw Error('premature');
 const from=python?'"0"':'-1',start=doc.getText().indexOf(from);
 if(start<0||!await ed.edit(e=>e.replace(new v.Range(doc.positionAt(start),doc.positionAt(start+from.length)),python?'"2"':'2'))||!await doc.save())throw Error('edit');
 note('saved');
 await launch();
 await wait(()=>proof().includes('meals=1 xp=10'),'meal');
 if(proof().split('resolved Moth').length!==2)throw Error('duplicate');
 note('PASS');reg.dispose();
};
