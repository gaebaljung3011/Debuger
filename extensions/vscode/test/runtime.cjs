const {test}=require('node:test');
const assert=require('node:assert/strict');
const {Runtime}=require('../dist/runtime');
function scenario(){
 const messages=[];
 const rt=new Runtime(line=>messages.push(line),()=>30000);
 const fail=rt.start('main',1);
 rt.exception(fail,1); rt.exception(fail,1);
 rt.exit(fail,0,1);
 assert.equal(messages.length,1);
 assert.match(messages[0],/^[a-f0-9-]{36} active 6$/);
 return {rt,messages};
}
test('saved change + fresh clean exit required',()=>{
 const {rt,messages}=scenario();
 rt.exit(rt.start('main',1),0,1);
 rt.exit(rt.start('other',2),0,2);
 rt.exit(rt.start('main',2),0,3);
 rt.exit(rt.start('main',2),1,2);
 rt.exit(rt.start('main',2),undefined,2);
 const stopped=rt.start('main',2);stopped.cancelled=true;rt.exit(stopped,0,2);
 assert.equal(messages.length,1);
 const clean=rt.start('main',2);rt.exit(clean,0,2);rt.exit(clean,0,2);
 assert.deepEqual(messages.map(x=>x.split(' ')[1]),['active','checking','resolved']);
 rt.exception(rt.start('main',3),3);
 assert.equal(messages.at(-1),messages[0].replace('active','reopened'));
});
test('replay preserves id, interrupted retry cannot reward',()=>{
 const {rt,messages}=scenario();
 const retry=rt.start('main',2); rt.disconnect(); rt.replay(); rt.exit(retry,0,2);
 assert.deepEqual(messages,[messages[0],messages[0]]);
});
test('closed file and cancelled sessions do not reward',()=>{
 const {rt,messages}=scenario();
 const retry=rt.start('main',2);rt.close('main');rt.exit(retry,0,2);
 rt.exit(rt.start('main',3),0,3);
 assert.equal(messages.length,2);assert.match(messages[1],/suspended/);
});
test('overlapping clean attempt cannot settle a newer failure',()=>{
 const {rt,messages}=scenario();
 const prior=rt.start('main',2);rt.exception(rt.start('main',2),2);rt.exit(prior,0,2);
 rt.exit(rt.start('main',2),0,2);
 assert.equal(messages.length,1);
});
const {NodeLaunch}=require('../dist/runtime');
function nodeRun(){
 const launch=new NodeLaunch();
 launch.event(true,'thread',{reason:'started'});
 launch.event(true,'thread',{reason:'exited'});
 return launch;
}
test('Node launcher needs location and nonzero process status',()=>{
 const launch=nodeRun();
 launch.event(true,'output',{category:'stderr',source:{},line:2,variablesReference:7});
 launch.event(false,'output',{category:'stderr',output:'Process exited with code 1\r\n'});
 assert.equal(launch.event(false,'terminated',{}),'failure');
 const warning=nodeRun();
 warning.event(true,'output',{category:'stderr',source:{},line:2,variablesReference:7});
 assert.equal(warning.event(false,'terminated',{}),undefined);
});
test('Node stop, restart and launch failure are not clean runs',()=>{
 const launch=nodeRun();launch.cancel();
 assert.equal(launch.event(false,'terminated',{}),undefined);
 assert.equal(nodeRun().event(false,'terminated',{restart:true}),undefined);
 assert.equal(new NodeLaunch().event(false,'terminated',{}),undefined);
 assert.equal(nodeRun().event(false,'terminated',{}),'clean');
});
