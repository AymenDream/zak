// ---------- Géométrie du pliage (demi-feuille, axe central x=100, nez en y=0) ----------
const HALF=[[0,0],[100,0],[100,280],[0,280]],SPINE=100,MAXF=6;
const area=p=>{let a=0;for(let i=0;i<p.length;i++){const q=p[i],r=p[(i+1)%p.length];a+=q[0]*r[1]-r[0]*q[1]}return a/2};
const centroid=p=>{let a=0,x=0,y=0;for(let i=0;i<p.length;i++){const q=p[i],r=p[(i+1)%p.length],c=q[0]*r[1]-r[0]*q[1];a+=c;x+=(q[0]+r[0])*c;y+=(q[1]+r[1])*c}return a?[x/(3*a),y/(3*a)]:p[0]};
// garde les points où f(p) >= 0
function clip(poly,f){const out=[];for(let i=0;i<poly.length;i++){const a=poly[i],b=poly[(i+1)%poly.length],fa=f(a),fb=f(b);
  if(fa>=0)out.push(a);if((fa>=0)!==(fb>=0)){const t=fa/(fa-fb);out.push([a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t])}}return out}
function inside(poly,x,y){let s=0;for(let i=0;i<poly.length;i++){const a=poly[i],b=poly[(i+1)%poly.length],c=(b[0]-a[0])*(y-a[1])-(b[1]-a[1])*(x-a[0]);if(Math.abs(c)<1e-9)continue;const g=c>0?1:-1;if(!s)s=g;else if(g!==s)return false}return true}
// plie en amenant p0 sur p1 : renvoie {layers, ok, why}
function foldPaper(layers,p0,p1){const dx=p1[0]-p0[0],dy=p1[1]-p0[1],l=Math.hypot(dx,dy);if(l<8)return{ok:false,why:'Glisse plus loin'};
  let n=[dx/l,dy/l];if(Math.abs(n[0])<.12)n=[0,Math.sign(n[1])];const m=[(p0[0]+p1[0])/2,(p0[1]+p1[1])/2],f=p=>(p[0]-m[0])*n[0]+(p[1]-m[1])*n[1];
  const rf=p=>{const d=f(p);return[p[0]-2*d*n[0],p[1]-2*d*n[1]]};
  const stay=[],move=[];let mA=0,bad=false;
  for(const L of layers){const s=clip(L,p=>f(p));if(s.length>2&&Math.abs(area(s))>.5)stay.push(s);
    const mv=clip(L,p=>-f(p));if(mv.length>2&&Math.abs(area(mv))>.5){const r=mv.map(rf);mA+=Math.abs(area(mv));
      if(mv.some(p=>f(p)<-.6&&p[0]>SPINE-.4&&Math.abs(rf(p)[0]-SPINE)>.6))bad='Le milieu doit rester droit';
      if(r.some(p=>p[0]>SPINE+.6))bad=bad||'Ça dépasse le milieu';
      if(r.some(p=>p[1]<-20||p[1]>300||p[0]<-20))bad=bad||'Ça sort de la feuille';
      move.push(r.reverse())}}
  if(mA<40)return{ok:false,why:'Rien à plier ici'};
  return{ok:!bad,why:bad||'',layers:stay.concat(move.reverse()),moving:move.length}}
// stats de vol à partir de la forme
function coverage(layers){const cells=[];for(let gx=0;gx<50;gx++)for(let gy=-5;gy<145;gy++){const x=gx*2+1,y=gy*2+1;let c=0;for(const L of layers)if(inside(L,x,y))c++;if(c)cells.push([x,y,c])}return cells}
function stats(layers,cells,keelX,o={}){let A=0,cy=0;for(const L of layers){const a=Math.abs(area(L));A+=a;cy+=centroid(L)[1]*a}
  const nose0=Math.min(...cells.map(c=>c[1]));let ycm=cy/A;ycm-=(o.nose||0)*(ycm-nose0)*.35;
  let nose=1e9,tail=-1e9,minx=1e9,wa=0,wy=0;for(const[x,y]of cells){nose=Math.min(nose,y);tail=Math.max(tail,y);if(x<keelX){wa+=4;wy+=y*4;minx=Math.min(minx,x)}}
  wa=Math.max(wa,400);const ycl=wy/wa,len=Math.max(40,tail-nose),span=Math.max(4,keelX-minx),keel=(SPINE-keelX)/40;
  const w=o.winglet||0,fl=o.flap||0,dh=o.dih||0;
  const margin=(ycl-ycm)/len+fl*.05;let stab=Math.max(-1,Math.min(1,margin/.07))+keel*.35+w*.3+dh*.35;
  let eff=Math.max(.2,Math.min(1,.45+stab*.55));if(margin>.16)eff*=Math.max(.55,1-(margin-.16)*3);
  const load=28000/wa*(1+.18*(o.nose||0)),AR=2*span*span/wa*(1-.2*w);
  const vt=3.8*Math.sqrt(load),glide=(3+3.5*Math.min(AR,1.4))*eff*(1+.1*w)*(1-.1*Math.abs(fl)),turn=(1.45-.6*Math.min(1,keel))*(1-.25*dh)*(1+.1*w);
  const name=o.engine?'Jet':eff<.5?'Le Bizarre':vt>6&&AR<.9?'Fléchette':AR>1.05?'Planeur':'Classique';
  return{vt,glide,turn,eff,AR,load,margin,name,len,span,ycm,nose,tail,opts:o}}
