// Pistache XL sprite generator (front view), all expressions for the desktop pet.
// Usage: node gen3.js <outDir>   -> sheet.png + manifest.json
const zlib = require('zlib'); const fs = require('fs'); const path = require('path');
const { HATS, EXTRA_OVER, grid: exGrid } = require('./extras.js');
const EXPR = require('./expressions.js');

// ---------- PNG encoder ----------
function crc32(buf){let c,crc=0xffffffff;for(let n=0;n<buf.length;n++){c=(crc^buf[n])&0xff;for(let k=0;k<8;k++)c=c&1?0xedb88320^(c>>>1):c>>>1;crc=(crc>>>8)^c;}return (crc^0xffffffff)>>>0;}
function chunk(t,d){const l=Buffer.alloc(4);l.writeUInt32BE(d.length);const td=Buffer.concat([Buffer.from(t),d]);const c=Buffer.alloc(4);c.writeUInt32BE(crc32(td));return Buffer.concat([l,td,c]);}
function png(grid,scale=1,bg=null){const h=grid.length*scale,w=grid[0].length*scale;const raw=Buffer.alloc((w*4+1)*h);
  for(let y=0;y<h;y++){raw[y*(w*4+1)]=0;for(let x=0;x<w;x++){const v=grid[Math.floor(y/scale)][Math.floor(x/scale)]||bg;const i=y*(w*4+1)+1+x*4;
    if(v){raw[i]=parseInt(v.slice(0,2),16);raw[i+1]=parseInt(v.slice(2,4),16);raw[i+2]=parseInt(v.slice(4,6),16);raw[i+3]=255;}}}
  const ih=Buffer.alloc(13);ih.writeUInt32BE(w,0);ih.writeUInt32BE(h,4);ih[8]=8;ih[9]=6;
  return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',ih),chunk('IDAT',zlib.deflateSync(raw)),chunk('IEND',Buffer.alloc(0))]);}

// ---------- palette ----------
const PAL={o:'0E0D15',D:'2F6B3A',d:'4E9A3C',g:'7BC043',h:'95D150',y:'CDEB7A',c:'FCEEB2',e:'E6BD5D',n:'C28E5C',
  m:'422B40',a:'EFA448',A:'B8642E',p:'241624',w:'FFFFFF',t:'DE553C',T:'AE2B32',k:'F0A08C',K:'E8707A',
  r:'EC7C86',R:'5A2438',W:'F4F4EE',G:'C9D3DA',B:'8FD3F4',b:'4FA8D8',V:'7C8BD6',z:'A99BDB',X:'D8343F'};
const REDS={D:'7A2A2A',d:'B23A36',g:'E0574A',h:'EE7A62',y:'F7B090'};
function rgb2hsl(h){let r=parseInt(h.slice(0,2),16)/255,g=parseInt(h.slice(2,4),16)/255,b=parseInt(h.slice(4,6),16)/255;const mx=Math.max(r,g,b),mn=Math.min(r,g,b);let H=0,S=0,L=(mx+mn)/2;if(mx!==mn){const d=mx-mn;S=L>0.5?d/(2-mx-mn):d/(mx+mn);H=mx===r?(g-b)/d+(g<b?6:0):mx===g?(b-r)/d+2:(r-g)/d+4;H*=60;}return [H,S,L];}
function hsl2rgb(H,S,L){const f=n=>{const k=(n+H/30)%12,a=S*Math.min(L,1-L);return L-a*Math.max(-1,Math.min(k-3,9-k,1));};return [f(0),f(8),f(4)].map(v=>Math.round(v*255).toString(16).padStart(2,'0')).join('').toUpperCase();}
function heat(hex,t){const [H,S,L]=rgb2hsl(hex);return hsl2rgb(H+(4-H)*t,Math.min(1,S*(1+0.15*t)),L+(t*0.02));}
const mix=(a,b,t)=>[0,2,4].map(i=>Math.round(parseInt(a.slice(i,i+2),16)*(1-t)+parseInt(b.slice(i,i+2),16)*t).toString(16).padStart(2,'0')).join('').toUpperCase();

// ---------- frog ----------
const W=40,H=40,CX=20,OY=4;
let P={by:22+OY,bw:32,bh:22,bn:3.0,ex:9,ey:9+OY,er:6.5,eyeR:4.6,belly:{y:26+OY,w:14,h:12},blush:{x:11,y:16+OY,w:3},mouthY:17+OY,mouthW:16};
const se=(px,py,cx,cy,a,b,n)=>Math.pow(Math.abs((px-cx)/a),n)+Math.pow(Math.abs((py-cy)/b),n)<=1;

function body(){
  const g=Array.from({length:H},()=>Array(W).fill(''));
  const kind=(x,y)=>{const px=x+0.5,py=y+0.5;
    if(se(px,py,CX,P.by,P.bw/2,P.bh/2,P.bn)) return 'body';
    for(const s of [-1,1]) if(Math.hypot(px-(CX+s*P.ex),py-P.ey)<=P.er) return 'bump';
    if(P.shape && P.shape(px,py)) return 'body';
    return null;};
  const ins=(x,y)=>x>=0&&y>=0&&x<W&&y<H&&!!kind(x,y);
  const bellyIn=(x,y)=>se(x+0.5,y+0.5,CX,P.belly.y,P.belly.w/2,P.belly.h/2,2);
  for(let y=0;y<H;y++)for(let x=0;x<W;x++){
    const k=kind(x,y); if(!k) continue; const px=x+0.5,py=y+0.5;
    let c='g';
    const rimR=!ins(x+1,y)&&px>CX, rimL=!ins(x-1,y)&&px<CX, rimB=!ins(x,y+1), rimT=!ins(x,y-1);
    if(se(px,py,CX,P.by-P.bh*0.32,P.bw*0.36,P.bh*0.28,2)) c='h';
    if(k==='bump') c='h';
    if(rimB||(rimR&&py>P.ey)||(rimL&&py>P.ey)) c='d';
    if(rimT) c= px<CX-2?'y':'h';
    if(bellyIn(x,y)&&k==='body'){const b2=(py-P.belly.y)/(P.belly.h/2); c=b2>0.55?'e':'c';
      if(!bellyIn(x-1,y)||!bellyIn(x+1,y)) c='e'; if(!bellyIn(x,y+1)) c='n';}
    g[y][x]=c;
  }
  if(!P.noArms) for(let y=0;y<H;y++)for(let x=0;x<W;x++){ // arms
    if(!g[y][x]||bellyIn(x,y)) continue; if(y+0.5<P.belly.y-P.belly.h*0.1) continue;
    if((bellyIn(x+1,y)&&x+0.5<CX)||(bellyIn(x-1,y)&&x+0.5>CX)) g[y][x]='o';
  }
  if(!P.noArms) for(const s of [-1,1]){ const hx=CX+s*(P.belly.w/2-1.5), hy=P.by+P.bh/2-1;
    for(const dx of [-1,0,1]){const x=Math.floor(hx+dx),y=Math.floor(hy); if(g[y]&&g[y][x]) g[y][x]=dx===0?'T':'t';} }
  const o=g.map(r=>r.slice());
  for(let y=0;y<H;y++)for(let x=0;x<W;x++) if(!g[y][x]&&[[1,0],[-1,0],[0,1],[0,-1]].some(([a,b])=>g[y+b]&&g[y+b][x+a])) o[y][x]='o';
  return o;
}

// eye: look=[dx,dy] in -1..1 ; lid: none|half|closed|angry|tired|happy|scared|wide|squint
function eye(g,cx,cy,side,lid,look){
  if(EYE_HOOK) return EYE_HOOK(g,cx,cy,side,lid,look);
  const R=P.eyeR, x0=Math.floor(cx-R-1),x1=Math.ceil(cx+R+1),y0=Math.floor(cy-R-1),y1=Math.ceil(cy+R+1);
  const inE=(x,y)=>Math.hypot(x+0.5-cx,y+0.5-cy)<=R;
  if(lid==='laugh'){ const bx=Math.floor(cx), by=Math.floor(cy); const pts=[[-2,-2],[-1,-1],[0,0],[-1,1],[-2,2],[-1,-2],[0,-1],[1,0],[0,1],[-1,2]]; for(const [a,b] of pts){ const x=bx+(side<0? a : -a-1)+ (side<0?0:0), y=by+b; g[y][x]='o'; } g[by+3][bx+(side<0?-3:2)]='B'; g[by+4][bx+(side<0?-3:2)]='b'; return; }
  if(lid==='happy'||lid==='closed'||lid==='sleep'){
    const up = lid==='happy';
    const r=R*0.75, ccy= up? cy+R*0.35 : cy-R*0.55;
    for(let x=x0;x<=x1;x++)for(let y=y0;y<=y1;y++){const d=Math.hypot(x+0.5-cx,y+0.5-ccy);
      if((up? y+0.5<ccy : y+0.5>ccy) && Math.abs(d-r)<0.55) g[y][x]='o';}
    return;
  }
  // frog eyes (validated board 8, C): the whole eye in her eye colour, a slit pupil lying down, no following the mouse.
  // Under a lid (half closed, tired, angry...) the pupil sits lower so it stays visible.
  const lidded = lid==='half'||lid==='tired'||lid==='squint'||lid==='angry';
  const ix=cx, iy=cy+(lidded? R*0.42 : 0), hl=R*0.57;
  for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){
    if(!inE(x,y)) continue; const px=x+0.5,py=y+0.5;
    const edge=!inE(x+1,y)||!inE(x-1,y)||!inE(x,y+1)||!inE(x,y-1);
    let c= py<cy-R*0.35 ? 'A' : 'a';
    if(lid==='scared'){ if(Math.hypot(px-ix,py-iy)<=1.2) c='p'; }
    else { const sx=Math.abs(px-ix), sy=Math.abs(py-iy), w=(lid==='wide'? hl-0.6 : hl); if(sy<=0.9 && sx<=w-(sy>0.5?0.8:0)) c='p'; }
    if(edge) c='o';
    g[y][x]=c;
  }
  // glints: top left, a little one bottom right
  if(lid!=='scared'){
    const put=(x,y)=>{x=Math.floor(x);y=Math.floor(y); if(g[y]&&g[y][x]&&g[y][x]!=='o'&&inE(x,y)) g[y][x]='w';};
    put(cx-R*0.45,cy-R*0.55); put(cx-R*0.45+1,cy-R*0.55); put(cx+R*0.45,cy+R*0.45);
    if(lid==='sparkle'){ put(cx-R*0.5,cy+R*0.3); put(cx+R*0.35,cy-R*0.5); }
  }
  // lids
  for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){
    if(!inE(x,y)) continue; const px=x+0.5,py=y+0.5;
    let lidY=null;
    if(lid==='half') lidY=cy-0.1;
    if(lid==='tired') lidY=cy-R*0.1;
    if(lid==='squint') lidY=cy+R*0.1;
    if(lid==='angry') lidY=cy-R*0.15 + side*-(px-cx)*0.6;
    if(lidY===null) continue;
    if(py<lidY-0.5) g[y][x]='h'; else if(py<lidY+0.5) g[y][x]='o';
    if(lid==='squint' && py>cy+R*0.55 && py<cy+R*0.55+1) g[y][x]='o';
  }
}
function hline(g,x0,x1,y,c){for(let x=x0;x<=x1;x++) g[y][x]=c;}
function mouth(g,type){
  const y=P.mouthY, hw=P.mouthW/2, L=Math.round(CX-hw), R=Math.round(CX+hw)-1;
  if(type==='smile'){ g[y-1][L]='m'; g[y-1][R]='m'; hline(g,L+1,R-1,y,'m'); }
  if(type==='grin'){ g[y-1][L]='m'; g[y-1][R]='m'; hline(g,L+1,R-1,y,'m'); let a,b;
    for(let i=1;i<=3;i++){ const ins=Math.ceil(i*i*0.34); a=L+1+ins; b=R-1-ins; hline(g,a,b,y+i,'R'); g[y+i][a]='m'; g[y+i][b]='m'; if(i>=2) for(let x=a+1;x<b;x++) g[y+i][x]='r'; }
    hline(g,a+1,b-1,y+4,'m'); }
  if(type==='flat'){ hline(g,CX-3,CX+2,y,'m'); }
  if(type==='frown'){ hline(g,CX-3,CX+2,y,'m'); g[y+1][CX-4]='m'; g[y+1][CX+3]='m'; }
  if(type==='wavy'){ for(let x=CX-5;x<CX+5;x++) g[y+((x-(CX-5))%2)][x]='m'; }
  if(type==='wavy2'){ for(let x=CX-5;x<CX+5;x++) g[y+1-((x-(CX-5))%2)][x]='m'; }
  if(type==='o'){ hline(g,CX-1,CX,y,'m'); g[y+1][CX-2]='m'; g[y+1][CX+1]='m'; hline(g,CX-1,CX,y+1,'R'); hline(g,CX-1,CX,y+2,'m'); }
  if(type==='pout'){ hline(g,CX-1,CX+2,y,'m'); g[y-1][CX+3]='m'; }
  if(type && type.startsWith('gape')){ // mouth opening wider and wider (feeding a file), level 1..4
    const n=+type[4], w=6+5*n, d=1+3*n, top=y-(n>=3?1:0)-(n>=4?1:0);
    hline(g,CX-Math.floor(w/2),CX+Math.ceil(w/2)-1,top,'m');
    for(let i=1;i<=d;i++){ const hw=Math.max(1,Math.round(w/2*Math.sqrt(1-Math.pow(i/(d+1),2)))); const a=CX-hw, b=CX+hw-1;
      if(!g[top+i]) break;
      for(let x=a;x<=b;x++) g[top+i][x]= i>d-Math.max(1,Math.floor(n*0.8)) ? 'r' : 'R';
      g[top+i][a-1]='m'; g[top+i][b+1]='m'; }
    const hb=Math.max(1,Math.round(w/2*Math.sqrt(1-Math.pow(d/(d+1),2)))); hline(g,CX-hb,CX+hb-1,top+d+1,'m');
    if(n>=2){ g[top+1][CX-Math.floor(w/2)+1]='W'; g[top+1][CX+Math.ceil(w/2)-2]='W'; }   // two little teeth
  }
  if(type==='open2'){ // same open mouth, trembling: 1px narrower
    hline(g,L+3,R-3,y,'m');
    for(let i=1;i<=4;i++){ const ins=Math.ceil(i*i*0.3)+2; const a=L+1+ins, b=R-1-ins; hline(g,a,b,y+i,'R'); g[y+i][a]='m'; g[y+i][b]='m'; if(i>=3) for(let x=a+1;x<b;x++) g[y+i][x]='r'; }
    hline(g,CX-3,CX+2,y+5,'m'); }
  if(type==='open'){ // wide open, tongue launched by the app
    hline(g,L+2,R-2,y,'m');
    for(let i=1;i<=4;i++){ const ins=Math.ceil(i*i*0.3)+1; const a=L+1+ins, b=R-1-ins; hline(g,a,b,y+i,'R'); g[y+i][a]='m'; g[y+i][b]='m';
      if(i>=3) for(let x=a+1;x<b;x++) g[y+i][x]='r'; }
    hline(g,CX-3,CX+2,y+5,'m'); }
  if(type==='yawn'){ hline(g,CX-2,CX+1,y,'m'); for(let i=1;i<=3;i++){ g[y+i][CX-3]='m'; g[y+i][CX+2]='m'; hline(g,CX-2,CX+1,y+i,i===3?'r':'R'); } hline(g,CX-2,CX+1,y+4,'m'); }
}
function stampS(g,rows,x0,y0){rows.forEach((r,y)=>[...r].forEach((c,x)=>{if(c!=='.'&&g[y0+y]&&x0+x>=0&&x0+x<W) g[y0+y][x0+x]=c;}));}

let BASE=body(), DECOR=null;   // DECOR: age decorations (brows, beard, legs…) drawn on each frame
// spec: {lid, look, mouth, blush:'k'|'K'|null, anger, sweat, red, squash, stretch}
function frame(spec){
  const g=BASE.map(r=>r.slice());
  for(const s of [-1,1]) for(let i=0;i<P.blush.w;i++){ const x=s<0? CX-P.blush.x-i : CX+P.blush.x+i-1; if(g[P.blush.y][x]&&spec.blush!==null) g[P.blush.y][x]=spec.blush||'k'; }
  for(const s of [-1,1]) eye(g,CX+s*P.ex,P.ey,s,spec.lid||'none',spec.look);
  mouth(g,spec.mouth||'smile');
  const top=Math.floor(P.ey-P.er);
  if(spec.anger) stampS(g,['.X.X.','XX.XX','.....','XX.XX','.X.X.'],Math.round(CX+P.ex+P.er-2),Math.max(0,top-2));
  if(spec.sweat) stampS(g,['.B.','BBb','BBb','.b.'],Math.round(CX-P.ex-P.er-1),Math.floor(P.ey-1));
  if(DECOR) DECOR(g,spec);
  let out=g;
  if(spec.red){ out=out.map(r=>r.map(c=>c in REDS? heat(PAL[c],spec.red) : c)); }
  out=out.map(r=>r.map(c=>!c?'':(c.length===6?c:PAL[c])));
  if(spec.squash){ for(let i=0;i<spec.squash;i++){ const R=26+OY; out=out.map((r,y)=> y===0? r.map(()=>'') : (y<=R? out[y-1].slice(): r.slice())); } }
  if(spec.stretch){ for(let i=0;i<spec.stretch;i++){ const R=24+OY; out=out.map((r,y)=> y<R? (out[y+1]||r).slice(): r.slice()); } }
  out.shift=(spec.squash||0)-(spec.stretch||0);   // how far the head moved (for hats)
  return out;
}

// her right arm raised, pointing out at you (b: 1 px higher, it wags)
function pointArm(g,b){
  const L=Array.from({length:H},()=>Array(W).fill('')), sk=PAL.g, hi=PAL.h;
  const dot=(x,y,r,c)=>{for(let yy=-2;yy<=2;yy++)for(let xx=-2;xx<=2;xx++) if(Math.hypot(xx,yy)<=r+0.2){const X=Math.round(x+xx),Y=Math.round(y+yy); if(L[Y]&&X>=0&&X<W) L[Y][X]=c;}};
  const sx=CX+P.bw/2-4, sy=P.by+2;                       // shoulder, on her side
  for(let i=0;i<=10;i++){ const t=i/10; dot(sx+t*(5-b),sy-t*(8+b),1,sk); }      // the arm goes up and out
  const hx=sx+5.5-b, hy=sy-9-b; dot(hx,hy,1.4,sk);                              // the hand
  for(let i=1;i<=3;i++){ const Y=Math.round(hy-1-i), X=Math.round(hx+0.3); if(L[Y]) L[Y][X]=sk; }   // the finger, up: "you!"
  if(L[Math.round(hy)-1]) L[Math.round(hy)-1][Math.round(hx)-1]=hi;
  const o=g.map(r=>r.slice());
  for(let y=0;y<H;y++)for(let x=0;x<W;x++){ if(L[y][x]) o[y][x]=L[y][x]; else if([[1,0],[-1,0],[0,1],[0,-1]].some(([a,c])=>L[y+c]&&L[y+c][x+a])) o[y][x]=PAL.o; }
  o.shift=g.shift; return o;
}
// lean the upper body sideways (listening / dancing): top rows move up to 2 px
function shear(g,dir){ const o=g.map((r,y)=>{ const s=dir*Math.floor(Math.max(0,30-y)/11); return r.map((_,x)=>{ const sx=x-s; return sx>=0&&sx<r.length? r[sx] : ''; }); }); o.shift=g.shift; return o; }

// small overlay sprites (drawn by the app above the frog)
PAL.P='5A4A6A';
const OVER={
  z:['zzz','.z.','zzz'],
  Z:['zzzz','..z.','.z..','zzzz'],
  bang:['.oo.','oXXo','oXXo','oXXo','.oo.','oXXo','.oo.'],
  dot:['.oo.','oWWo','oWWo','.oo.'],
  steam:['.WW.','WWWW','WGGW','.WW.'],
  heart:['.o.o.','oKoKo','oKKKo','.oKo.','..o..'],
  drop:['.B.','BWB','BBb','.b.'],
  ha:['K.K.KKK','K.K.K.K','KKK.KKK','K.K.K.K','K.K.K.K'],
  fly0:['bb.bb','bbpbb','.ppp.','..p..'],
  fly1:['.....','bbpbb','bppPb','..p..'],
  santa:['........oWW.','.......oXWWo','......oXXoo.','....ooXXXo..','...oXXXXTo..','..oXXXXXTo..','.oWWWWWWWWo.','.oWWWWWWWWo.','..oooooooo..'],
  waveL:['.o','o.','o.','.o'],
  waveR:['o.','.o','.o','o.'],
};
const overGrid=(rows)=>{const h=rows.length,w=Math.max(...rows.map(r=>r.length));return Array.from({length:h},(_,y)=>Array.from({length:w},(_,x)=>{const c=rows[y][x]; return !c||c==='.'?'':PAL[c];}));};

// ---------- build all frames ----------
// ---- the trance of the tool ring around the mouse (validated boards 11 to 13): she comes to the middle of the ring with her eyes
// a quarter bigger and a starry night inside them (16 steps: the little stars drift and twinkle, each on its own), a very wide open mouth,
// and praying hands under it; the forearms melt into her body (dark green edge on her, black only outside)
let EYE_HOOK=null;
const TWK=['FFFFFF','FFFFFF','DCE8FF','A9C4FF','','A9C4FF','DCE8FF','FFFFFF'], TRANCE_N=16;
function cosmicEye(t){ return function(g,cx,cy,side){
  const R=P.eyeR, inE=(x,y)=>Math.hypot(x+0.5-cx,y+0.5-cy)<=R;
  const inside=(x,y)=>inE(x,y)&&inE(x+1,y)&&inE(x-1,y)&&inE(x,y+1)&&inE(x,y-1);
  for(let y=Math.floor(cy-R-1);y<=Math.ceil(cy+R+1);y++)for(let x=Math.floor(cx-R-1);x<=Math.ceil(cx+R+1);x++){
    if(!g[y]||x<0||x>=W||!inE(x,y)) continue;
    if(!inside(x,y)){ g[y][x]='o'; continue; }
    const dy=y+0.5-cy; g[y][x]= dy<-R*0.3?'141A44':dy<R*0.35?'262A6E':'43338E';
  }
  const put=(px,py,c)=>{ const x=Math.floor(px),y=Math.floor(py); if(g[y]&&inside(x,y)) g[y][x]=c; };
  for(let i=0;i<8;i++){ const r=0.25+((i*37+(side>0?11:0))%10)/13, a0=i*2.4+(side>0?1:0), ph=(i*3+(side>0?2:0))%8;
    const a=a0+0.35*Math.sin(2*Math.PI*t/TRANCE_N+i), c=TWK[(t+ph)%8];
    if(c) put(cx+Math.cos(a)*r*(R-1.2), cy+Math.sin(a)*r*(R-1.2), c); }
  put(cx-R*0.5,cy-R*0.55,'FFFFFF'); put(cx-R*0.5+1,cy-R*0.55,'FFFFFF'); put(cx-R*0.5,cy-R*0.55+1,'DCE8FF');   // the shine of the eye
};}
// on a finished frame (colours): a very wide open mouth, less deep than gape so the hands fit under it
function wideMouth(f){
  const top=P.mouthY, w=Math.min(22,(P.mouthW+6)&~1), d=P.mouthW>=14?6:5, M='422B40', set2=(x,y,c)=>{ if(f[y]&&x>=0&&x<W) f[y][x]=c; };
  for(let x=CX-w/2;x<CX+w/2;x++) set2(x,top,M);
  let hb=0;
  for(let i=1;i<=d;i++){ const hw=Math.max(1,Math.round(w/2*Math.sqrt(1-Math.pow(i/(d+1),2)))), a=CX-hw, b=CX+hw-1;
    for(let x=a;x<=b;x++) set2(x,top+i,i>d-2?'EC7C86':'5A2438'); set2(a-1,top+i,M); set2(b+1,top+i,M); hb=hw; }
  for(let x=CX-hb;x<CX+hb;x++) set2(x,top+d+1,M);
  set2(CX-w/2+1,top+1,'F4F4EE'); set2(CX+w/2-2,top+1,'F4F4EE');
}
const HANDS_T=['..oo.oo..','.ohhoggo.','.ohhoggo.','.ohhoggo.','.ohhoggo.','oohhoggoo','ohhhogggo','ohhhogggo','.ooooooo.'];
function prayHands(f,edge){
  const top=P.mouthY+7, ay=Math.round(P.by+P.bh/2-2), ox=Math.round(P.bw/2-3), K=PAL.o;
  const on=(x,y)=>!!(f[y]&&f[y][x]&&f[y][x]!==K);            // on her body (not the outline, not outside)
  const A=Array.from({length:H},()=>Array(W).fill(''));
  for(const s of [-1,1]){ const x0=CX+s*ox, x1=CX+s*5, n=Math.abs(x1-x0)*2;
    for(let i=0;i<=n;i++){ const x=Math.round(x0+(x1-x0)*i/n); for(const [dx,dy] of [[0,0],[1,0],[-1,0],[0,1],[0,-1]]) if(A[ay+dy]) A[ay+dy][x+dx]=PAL.g; } }
  const O=A.map(r=>r.slice());
  for(let y=0;y<H;y++)for(let x=0;x<W;x++){
    if(A[y][x]){ if(!A[y-1]||!A[y-1][x]) O[y][x]=PAL.h; else if(!A[y+1]||!A[y+1][x]) O[y][x]=PAL.d; continue; }
    if([[1,0],[-1,0],[0,1],[0,-1]].some(([a,b])=>A[y+b]&&A[y+b][x+a])) O[y][x]= on(x,y) ? edge : K;
  }
  O.forEach((r,y)=>r.forEach((v,x)=>{ if(v) f[y][x]=v; }));
  const pal={o:K,h:PAL.h,g:PAL.g};
  HANDS_T.forEach((r,y)=>[...r].forEach((c,x)=>{ if(c!=='.'&&f[top+y]) f[top+y][CX-4+x]=pal[c]; }));
  for(const x of [CX-4,CX+4]) for(const y of [ay-1,ay]) if(f[y]&&f[y][x]===K&&y>=top) f[y][x]=edge;      // the forearms flow into the hands
}
function tranceFrames(){
  const out={}, P0=P, B0=BASE, arms=!P0.noArms;
  P=Object.assign({},P0,{noArms:true,er:P0.er*1.25,eyeR:P0.eyeR*1.25,ex:P0.ex+0.3,ey:P0.ey-1}); BASE=body();
  for(let t=0;t<TRANCE_N;t++){
    EYE_HOOK=cosmicEye(t); const f=frame({mouth:'none',blush:'K'}); EYE_HOOK=null;
    wideMouth(f); if(arms) prayHands(f,PAL.d);
    f.shift=Math.floor(P.ey-P.er)-Math.floor(P0.ey-P0.er);      // the hat sits higher on the bigger eyes
    out['trance_'+t]=f;
  }
  P=P0; BASE=B0; return out;
}
function buildFrames(){
const frames={};
const dirs=[-1,0,1];
for(const dx of dirs)for(const dy of dirs)for(const b of [0,1]){
  frames[`idle_${dx}_${dy}_${b}`]=frame({look:[dx,dy],mouth:'smile',squash:b});
  frames[`annoyed_${dx}_${dy}_${b}`]=frame({lid:'angry',look:[dx,dy],mouth:'frown',blush:'K',squash:b});
  const lis=frame({lid:'sparkle',look:[dx,dy],mouth:'o',squash:b});
  frames[`listenL_${dx}_${dy}_${b}`]=shear(lis,-1); frames[`listenR_${dx}_${dy}_${b}`]=shear(lis,1);
}
for(const b of [0,1]){
  frames[`blink1_${b}`]=frame({lid:'half',mouth:'smile',squash:b});
  frames[`blink2_${b}`]=frame({lid:'closed',mouth:'smile',squash:b});
  frames[`sleep_${b}`]=frame({lid:'sleep',mouth:'flat',squash:b});
  frames[`think_${b}`]=frame({look:[1,-1],mouth:'pout',squash:b});
  frames[`thinkL_${b}`]=frame({look:[-1,-1],mouth:'pout',squash:b});
  frames[`happy_${b}`]=frame({lid:'happy',mouth:'grin',squash:b});
  frames[`angry_${b}`]=frame({lid:'angry',look:[0,0],mouth:'frown',blush:'K',anger:1,squash:b});
  frames[`drag_${b}`]=frame({lid:'scared',mouth:b?'wavy2':'wavy',sweat:1,stretch:2,look:[b?1:-1,0]});
  frames[`dscream_${b}`]=frame({lid:'scared',mouth:b?'open2':'open',sweat:1,stretch:2,look:[b?1:-1,0]});
  frames[`scream_${b}`]=frame({lid:'scared',mouth:b?'open2':'open',sweat:1,stretch:1,look:[b?1:-1,0]});
  frames[`fall_${b}`]=frame({lid:'scared',mouth:'o',stretch:1,look:[b?1:-1,0]});
  frames[`roll_${b}`]=frame({lid:'scared',mouth:b?'wavy2':'wavy',look:[b?1:-1,b?1:-1]});
  frames[`laugh_${b}`]=frame({lid:'laugh',mouth:'grin',blush:'K',squash:b?2:0});
  frames[`panic_${b}`]=frame({lid:'scared',mouth:b?'wavy2':'wavy',sweat:1,blush:null,look:[b?1:-1,0]});
  frames[`intense_${b}`]=frame({lid:'squint',look:[0,1],mouth:'wavy',sweat:1,blush:'K',squash:b});
}
frames.sleep_peek=frame({lid:'tired',look:[0,0],mouth:'flat'});
frames.yawn=frame({lid:'closed',mouth:'yawn'});
frames.alert=frame({lid:'wide',look:[0,0],mouth:'o'});
frames.attack=frame({lid:'angry',look:[0,0],mouth:'open',blush:'K',anger:1});
frames.snap=frame({lid:'none',look:[1,-1],mouth:'open'});
frames.gulp=frame({lid:'happy',mouth:'flat',blush:'K',squash:1});
frames.grumpy=frame({lid:'angry',look:[0,0],mouth:'frown',blush:'K',anger:1,squash:1});
frames.land=frame({lid:'closed',mouth:'flat',squash:2});
frames.love=frame({lid:'happy',mouth:'smile',blush:'K'});
for(let n=1;n<=4;n++) frames['eat_'+n]=frame({lid:n>=4?'wide':'sparkle',look:[0,-1],mouth:'gape'+n,blush:n>=3?'K':undefined,stretch:n>=3?1:0});
frames.chomp=frame({lid:'happy',mouth:'flat',blush:'K',squash:2});
frames.dance_0=shear(frame({lid:'happy',mouth:'grin',blush:'K'}),-1);
frames.dance_1=shear(frame({lid:'happy',mouth:'grin',blush:'K',squash:1}),1);
// she points at you (water / bed time reminders): her right arm up, the finger out
for(const [k,spec] of [['point',{lid:'sparkle',mouth:'grin',blush:'K'}],['pointsleepy',{lid:'half',mouth:'smile',blush:'K'}]]) for(const b of [0,1]) frames[k+'_'+b]=pointArm(frame(spec),b);


// validated expressions (board G) and Tamagotchi faces
Object.assign(frames, EXPR.make(frame, P, mix));
Object.assign(frames, tranceFrames());
return frames;
}
const frames=buildFrames();

// ---------- pack ----------
const names=Object.keys(frames), cols=10, rows=Math.ceil(names.length/cols);
// 5 copies of the sheet, from green (0) to fully red (4): the app cross-fades between neighbours
// so the frog warms up / cools down progressively (green -> yellow -> orange -> red, never muddy)
const HEATS=[0,0.25,0.5,0.75,1];
const GREENS=new Set(['D','d','g','h','y'].map(k=>PAL[k]));
const sheets=HEATS.map(()=>Array.from({length:rows*H},()=>Array(cols*W).fill('')));
const manifest={frameW:W,frameH:H,cols,heats:HEATS.length,frames:{},shifts:{},hat:[23,0],overlays:{},mouth:[CX,P.mouthY+3],eyesY:P.ey,feetY:P.by+P.bh/2};
names.forEach((n,i)=>{const fx=(i%cols)*W, fy=Math.floor(i/cols)*H; manifest.frames[n]=i; manifest.shifts[n]=frames[n].shift||0;
  frames[n].forEach((r,y)=>r.forEach((v,x)=>{ if(!v) return; HEATS.forEach((h,k)=>{ sheets[k][fy+y][fx+x]= (h>0 && GREENS.has(v)) ? heat(v,h) : v; }); }));});
const sheet=sheets[0];
// overlays in an extra strip
const ovs=[...Object.entries(OVER).map(([k,rows])=>[k,overGrid(rows)]), ...Object.entries(EXTRA_OVER).map(([k,o])=>[k,exGrid(o.rows,o.pal)])];
let ox=0; const strip=Array.from({length:Math.max(16,...ovs.map(([,g])=>g.length))},()=>Array(ovs.reduce((s,[,g])=>s+g[0].length+1,0)).fill(''));
for(const [k,gq] of ovs){ gq.forEach((r,y)=>r.forEach((v,x)=>{ if(v) strip[y][ox+x]=v; })); manifest.overlays[k]=[ox,0,gq[0].length,gq.length]; ox+=gq[0].length+1; }
// hats strip (drawn behind the frog at frame position manifest.hatAt)
const hatKeys=Object.keys(HATS); const hatStrip=Array.from({length:22},()=>Array(hatKeys.length*25).fill(''));
manifest.hats={}; manifest.hatAt=[8,8];   // x, and y of the bottom of the brim (sits on the top of the eyes)
hatKeys.forEach((k,i)=>{ const hg=exGrid(HATS[k].rows.map(r=>r.padEnd(24,'.').slice(0,24)),HATS[k].pal); hg.forEach((r,y)=>r.forEach((v,x)=>{ if(v) hatStrip[y][i*25+x]=v; })); manifest.hats[k]=[i*25,0,24,hg.length,HATS[k].name]; });
// companion frogs: same art, other colours (greens -> blue, pink, gold, purple)
const COMP=[205,335,45,275]; manifest.companions=COMP.length;
const compSheets=COMP.map(()=>Array.from({length:rows*H},()=>Array(cols*W).fill('')));
names.forEach((n,i)=>{const fx=(i%cols)*W, fy=Math.floor(i/cols)*H; frames[n].forEach((r,y)=>r.forEach((v,x)=>{ if(!v) return; COMP.forEach((hue,k)=>{ compSheets[k][fy+y][fx+x]= GREENS.has(v) ? (()=>{const [h,s,l]=rgb2hsl(v); return hsl2rgb(hue,s,l);})() : v; }); }));});
const out=process.argv[2]||'.'; fs.mkdirSync(out,{recursive:true});
sheets.forEach((s,k)=>fs.writeFileSync(path.join(out,'sheet'+k+'.png'),png(s)));
fs.writeFileSync(path.join(out,'overlays.png'),png(strip));
fs.writeFileSync(path.join(out,'hats.png'),png(hatStrip));
compSheets.forEach((s,k)=>fs.writeFileSync(path.join(out,'comp'+k+'.png'),png(s)));
// the 9 ages: one sheet each (green only; the app makes the redder copies), same frame order as the adult
{
  const { STAGES } = require('./ages.js');
  const P0 = P;
  manifest.stages = { adult: 4, names: STAGES.map(st => st.name), mouth: [], hatY: [], eyesY: [], ex: [], eyeR: [] };
  STAGES.forEach((st, si) => {
    P = st.P; BASE = body(); DECOR = st.decor || null;
    manifest.stages.mouth.push([CX, P.mouthY + 3]); manifest.stages.hatY.push(Math.floor(P.ey - P.er) + 2); manifest.stages.eyesY.push(P.ey); manifest.stages.ex.push(P.ex); manifest.stages.eyeR.push(P.eyeR);
    if (si === 4) return;
    const fr = buildFrames();
    const sh = Array.from({ length: rows * H }, () => Array(cols * W).fill(''));
    names.forEach((n, i) => { const fx = (i % cols) * W, fy = Math.floor(i / cols) * H; (fr[n] || []).forEach((r, y) => r.forEach((v, x) => { if (v) sh[fy + y][fx + x] = v; })); });
    fs.writeFileSync(path.join(out, 'stage' + si + '.png'), png(sh));
    if (process.argv[3] === 'ages') fs.writeFileSync(path.join(out, 'age' + si + '.png'), png([fr.idle_0_0_0, fr.happy_0, fr.knock_0, fr.laugh_0].reduce((a, g) => a.map((r, y) => r.concat([''], g[y]))), 6, 'F4F1EA'));
  });
  P = P0; BASE = body(); DECOR = null;
}
fs.writeFileSync(path.join(out,'manifest.json'),JSON.stringify(manifest,null,1));
// app icon (.ico with PNG entries) from the neutral frame
{
  const f=frames['idle_0_0_0'], crop=f.slice(5,37).map(r=>r.slice(4,36));
  const imgs=[1,2,8].map(s=>png(crop,s));
  const sizes=[32,64,256];
  const head=Buffer.alloc(6); head.writeUInt16LE(0,0); head.writeUInt16LE(1,2); head.writeUInt16LE(imgs.length,4);
  let off=6+16*imgs.length; const dirs=imgs.map((im,i)=>{const e=Buffer.alloc(16); const s=sizes[i]; e[0]=s>=256?0:s; e[1]=s>=256?0:s; e[2]=0; e[3]=0; e.writeUInt16LE(1,4); e.writeUInt16LE(32,6); e.writeUInt32LE(im.length,8); e.writeUInt32LE(off,12); off+=im.length; return e;});
  fs.writeFileSync(path.join(out,'pistache.ico'),Buffer.concat([head,...dirs,...imgs]));
  fs.writeFileSync(path.join(out,'frog_portrait.png'),png(frames['happy_0'].slice(3,37).map(r=>r.slice(3,37))));
}
if(process.argv[3]==='preview'){
  const pick=['knock_0','cry_0','cry_1','cry_2','clap_0','clap_1','puppy_0','seasick_0','seasick_1','tired_0','shower_1','sick_0'].map(n=>{frames['__'+n]=frames[n]; return '__'+n;}); if(false)
  for(const k of Object.keys(HATS)){ const hg=exGrid(HATS[k].rows.map(r=>r.padEnd(24,'.').slice(0,24)),HATS[k].pal); const base=frames['idle_0_0_0']; const f=Array.from({length:H+6},()=>Array(W).fill('')); hg.forEach((r,y)=>r.forEach((v,x)=>{ if(v&&f[y]) f[y][8+x]=v; })); base.forEach((r,y)=>r.forEach((v,x)=>{ if(v) f[y+6][x]=v; })); frames['__'+k]=f; pick.push('__'+k); }
  const pc=7, pr=Math.ceil(pick.length/pc); const PH=H+8; const pv=Array.from({length:pr*PH},()=>Array(pc*(W+2)).fill(''));
  pick.forEach((n,i)=>frames[n].forEach((r,y)=>r.forEach((v,x)=>{ if(v&&y<PH) pv[Math.floor(i/pc)*PH+y][(i%pc)*(W+2)+x]=v; })));
  fs.writeFileSync(path.join(out,'preview.png'),png(pv,4,'F4F1EA'));
}
if(process.argv[3]==='eyes'){
  const pick=(process.argv[4]||'idle_0_0_0,idle_-1_0_0,idle_1_0_0,idle_0_-1_0,idle_0_1_0').split(',');
  const crop=(g)=>process.argv[5]==="full"?g:g.slice(4,24).map(r=>r.slice(4,36));
  const cs=pick.map(n=>crop(frames[n]));
  const pv=cs[0].map((_,y)=>cs.flatMap((c,i)=>i?['',...c[y]]:c[y]));
  fs.writeFileSync(path.join(out,'eyes.png'),png(pv,8,'F4F1EA'));
}
console.log(names.length+' frames');
