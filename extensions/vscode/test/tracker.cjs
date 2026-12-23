const test=require('node:test'),assert=require('node:assert/strict');
const {Tracker,finding}=require('../dist/tracker');
const f=(n=1,c='2322')=>finding('ts',c,'private diagnostic',0,n,n+2);
const start=()=>{
 const out=[],t=new Tracker({appear:2,resolve:5,reopen:30},l=>out.push(l));
 t.update([f()],0,true);t.tick(2000);
 return {out,t};
};
const edit=(t,now=2100)=>t.edit([{rangeOffset:0,rangeLength:0,text:'\n\n'}],now);
test('one id per moved duplicate',()=>{
 const {t}=start();t.update([f(),f(10)],2100,true);
 const ids=t.rows.map(e=>e.id);edit(t);t.update([f(12),f(3)],2300,true);
 assert.deepEqual(t.rows.map(e=>e.id),ids);assert.deepEqual(t.rows.map(e=>e.start),[3,12]);
});
test('brief diagnostics do not appear',()=>{
 const out=[],t=new Tracker({appear:2,resolve:5,reopen:30},l=>out.push(l));
 t.update([f()],0,true);t.update([],1900,true);t.tick(6000);assert.equal(out.length,0);
});
test('requires edit and new diagnostics',()=>{
 const {t}=start();t.update([],2100,true);t.tick(9000);assert.equal(t.rows[0].status,'suspended');
});
test('same count new code',()=>{
 const {t}=start();edit(t);t.update([f(3,'2304')],2300,true);t.tick(4400);
 assert.deepEqual(t.rows.map(e=>e.status),['checking','active']);
});
test('reopen same id',()=>{
 const {t,out}=start();edit(t);t.update([],2250,true);t.tick(7249);
 assert.equal(t.rows[0].status,'checking');t.tick(7250);t.update([f(3)],9000,true);
 assert.deepEqual(out.map(l=>l.split(' ')[1]),['active','checking','resolved','reopened']);
 assert.equal(new Set(out.map(l=>l.split(' ')[0])).size,1);
 assert.ok(out.every(l=>!l.includes('private')));
});
test('interrupted and reconnect',()=>{
 const {t,out}=start();edit(t);t.update([],2300,true);t.suspend(2500);t.tick(12000);t.replay();
 assert.match(out.at(-1),/suspended/);t.update([f()],12500,false);assert.match(out.at(-1),/active/);
});
test('temporary disappearance',()=>{
 const {t}=start();edit(t);t.update([],2300,true);t.update([f(3)],3000,true);t.tick(9000);
 assert.equal(t.rows[0].status,'active');
});
test('bulk and duplicate collapse',()=>{
 const {t}=start();t.update([f(),...Array.from({length:2000},(_,i)=>f(i))],3000,true);
 assert.equal(t.rows.length,2000);
});
test('expiry creates new id',()=>{
 const {t}=start();const id=t.rows[0].id;edit(t);t.update([],2300,true);t.tick(7400);
 t.update([f()],40000,true);assert.notEqual(t.rows[0].id,id);
});
