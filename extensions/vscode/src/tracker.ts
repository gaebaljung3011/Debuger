import {randomUUID,createHash} from "node:crypto";

export type Options={appear:number,resolve:number,reopen:number};
export type Finding={key:string,kind:number,start:number,end:number};
type Status="pending"|"active"|"checking"|"resolved"|"suspended"|"reopened";
type Entry=Finding & {id:string, first:number, last:number, status:Status, since:number, edited:boolean};
export function finding(source:string,code:string,message:string,severity:number,start:number,end:number):Finding{
    const key=createHash("sha256").update(JSON.stringify([source,code,severity,message.trim().replace(/\s+/g," ")])).digest("hex");
    let kind=5;
    if(/^(2304|2552|CS0103|reportUndefinedVariable|no-undef)$/.test(code))kind=1;
    else if(/^(2322|2345|2362|CS0029|CS1503|reportAssignmentType)$/.test(code))kind=2;
    else if(/^(2307|2339|CS0246|CS1061|reportMissingImports)$/.test(code))kind=3;
    else if(/^(100[235]|1109|1128|113[1456]|CS100[123]|CS1513|SyntaxError)$/.test(code))kind=0;
    return {key,kind,start,end};
}
export class Tracker {
    rows:Entry[]=[];
    constructor(public opt:Options,private send:(line:string)=>void){}
    private emit(e:Entry){
        if(e.status!=="pending")this.send([e.id,e.status,e.kind].join(" "));
    }
    private change(e:Entry,status:Status,t:number){
        if(e.status===status)return;
        e.status=status;e.since=t;this.emit(e);
    }
    edit(changes:{rangeOffset:number,rangeLength:number,text:string}[],now:number){
        for(const c of [...changes].sort((a,b)=>b.rangeOffset-a.rangeOffset)){
            const move=(n:number)=>n<c.rangeOffset?n:n>=c.rangeOffset+c.rangeLength?
                n+c.text.length-c.rangeLength:c.rangeOffset;
            for(const e of this.rows){
                e.start=move(e.start);e.end=move(e.end);e.edited=true;
                if(e.status==="checking")this.change(e,"suspended",now);
                if(e.status==="pending")e.first=now;
            }
        }
    }
    suspend(now:number){
        this.rows=this.rows.filter(e=>e.status!=="pending");
        for(const e of this.rows){
            e.edited=false;
            if(e.status!=="resolved")this.change(e,"suspended",now);
        }
    }
    // 편집 이후의 새 진단 이벤트만 사라진 항목의 해결 대기를 시작할 수 있다.
    update(list:Finding[],now:number,fresh:boolean){
        const groups=new Map<string,Entry[]>();
        this.expire(now);
        for(const e of this.rows){
            if(!groups.has(e.key))groups.set(e.key,[]);
            groups.get(e.key)!.push(e);
        }
        const used=new Set<Entry>();
        const seen=new Set<string>();
        const incoming=list.filter(f=>{
            const k=f.key+":"+f.start+":"+f.end;
            if(seen.has(k))return false;
            seen.add(k);return true;
        });
        // 위치가 정확히 일치하는 항목을 먼저 예약한 후 나머지는 가장 가까운 범위와 연결한다.
        const exact=new Map<string,Entry>();
        const token=(f:Finding)=>f.key+":"+f.start+":"+f.end;
        for(const e of this.rows)exact.set(token(e),e);
        const pairs=new Map<Finding,Entry>();
        for(const f of incoming){
            const e=exact.get(token(f));
            if(e){used.add(e);pairs.set(f,e);}
        }
        for(const f of incoming){
            let best=pairs.get(f);
            if(!best){
                let score=Infinity;
                for(const e of groups.get(f.key)??[]){
                    if(used.has(e))continue;
                    const dist=Math.abs(e.start-f.start)+Math.abs(e.end-f.end);
                    if(dist<score){best=e;score=dist;}
                }
            }
            if(!best){
                best={...f,id:randomUUID(),first:now,last:now,status:"pending",since:now,edited:false};
                this.rows.push(best);
            }else{
                Object.assign(best,f);best.last=now;
                if(fresh)best.edited=false;
                if(best.status==="resolved")this.change(best,"reopened",now);
                else if(best.status==="checking"||best.status==="suspended")this.change(best,"active",now);
            }
            used.add(best);
        }
        this.rows=this.rows.filter(e=>{
            if(used.has(e)||e.status==="resolved"||e.status==="checking")return true;
            if(e.status==="pending")return false;
            if(fresh&&e.edited)this.change(e,"checking",now);
            else this.change(e,"suspended",now);
            e.edited=false;return true;
        });
    }
    private expire(now:number){
        this.rows=this.rows.filter(e=>e.status!=="resolved"||now-e.since<=this.opt.reopen*1000);
    }
    tick(now:number){
        this.expire(now);
        for(const e of this.rows){
            if(e.status==="pending"&&!e.edited&&now-e.first>=1000*this.opt.appear)this.change(e,"active",now);
            if(e.status==="checking"&&now-e.since>=1000*this.opt.resolve)this.change(e,"resolved",now);
        }
    }
    replay(){for(const e of this.rows)if(e.status!=="resolved")this.emit(e);}
}

