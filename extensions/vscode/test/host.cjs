const v=require('vscode'),fs=require('node:fs'),path=require('node:path');
exports.run=async()=>{
 const root=v.workspace.workspaceFolders[0].uri.fsPath;
 if(path.basename(root)!=='fixture'||path.basename(path.dirname(root))!=='v0.6')throw Error('검토 폴더 필요');
 const file=path.join(root,'sample.ts'), log=path.join(root,'..','code-review.txt');
 const wait=async fn=>{for(let i=0;i<180;i++){if(fn())return;await new Promise(r=>setTimeout(r,150));}throw Error('시간 초과');};
 const document=await v.workspace.openTextDocument(v.Uri.file(file));
 const editor=await v.window.showTextDocument(document);
 await v.extensions.getExtension('gaebaljung.debugger-companion').activate();
 await wait(()=>v.languages.getDiagnostics(document.uri).some(d=>d.code===2322));
 await wait(()=>fs.readFileSync(log,'utf8').includes('captured'));
 await wait(()=>fs.readFileSync(log,'utf8').split('active Mosquito').length>=3);
 await editor.edit(e=>e.insert(new v.Position(0,0),'\n\n'));
 await wait(()=>v.languages.getDiagnostics(document.uri).some(d=>d.code===2322&&d.range.start.line===2));
 await new Promise(r=>setTimeout(r,500));
 await editor.edit(e=>e.replace(document.lineAt(2).range,'const total: number = 5;'));
 await wait(()=>v.languages.getDiagnostics(document.uri).length===0);
 await wait(()=>fs.readFileSync(log,'utf8').includes('meals=1'));
 const proof=fs.readFileSync(log,'utf8');
 if(!proof.includes('disconnected')||!proof.includes('xp=10')||proof.split('active Mosquito').length!==3)throw Error('재연결 또는 중복 확인 실패');
};


