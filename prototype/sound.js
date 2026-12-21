// ---------- Son : tout est synthétisé (Web Audio), aucun fichier ----------
const Snd=(()=>{
  let ac=null,master,musicG,sfxG,noiseBuf,mode=0;  // mode 0 tout, 1 effets seuls, 2 muet
  try{mode=+localStorage.getItem('zak.sound')||0}catch(e){}
  let hype=false,aimO=null,windN=null;
  function init(){if(ac)return true;const C=window.AudioContext||window.webkitAudioContext;if(!C)return false;
    try{ac=new C()}catch(e){return false}
    const comp=ac.createDynamicsCompressor();comp.threshold.value=-14;comp.ratio.value=4;comp.connect(ac.destination);
    master=ac.createGain();master.gain.value=.9;master.connect(comp);
    musicG=ac.createGain();sfxG=ac.createGain();musicG.connect(master);sfxG.connect(master);applyMode();
    noiseBuf=ac.createBuffer(1,ac.sampleRate,ac.sampleRate);const d=noiseBuf.getChannelData(0);for(let i=0;i<d.length;i++)d[i]=Math.random()*2-1;
    startMusic();return true}
  function applyMode(){if(!ac)return;const t=ac.currentTime;musicG.gain.setTargetAtTime(mode===0?.55:0,t,.05);sfxG.gain.setTargetAtTime(mode<2?.8:0,t,.05)}
  const now=()=>ac.currentTime;
  const mtof=m=>440*2**((m-69)/12);
  function env(g,t,a,peak,dec){g.gain.setValueAtTime(0,t);g.gain.linearRampToValueAtTime(peak,t+a);g.gain.exponentialRampToValueAtTime(.0001,t+a+dec)}
  function tone(dest,type,f,t,dur,vol,f2){const o=ac.createOscillator(),g=ac.createGain();o.type=type;o.frequency.setValueAtTime(f,t);if(f2)o.frequency.exponentialRampToValueAtTime(f2,t+dur);
    env(g,t,.005,vol,dur);o.connect(g);g.connect(dest);o.start(t);o.stop(t+dur+.05);return o}
  function noise(dest,t,dur,vol,ftype,f,f2,q=1){const s=ac.createBufferSource(),fl=ac.createBiquadFilter(),g=ac.createGain();s.buffer=noiseBuf;s.loop=true;
    fl.type=ftype;fl.frequency.setValueAtTime(f,t);if(f2)fl.frequency.exponentialRampToValueAtTime(f2,t+dur);fl.Q.value=q;
    env(g,t,.004,vol,dur);s.connect(fl);fl.connect(g);g.connect(dest);s.start(t,Math.random());s.stop(t+dur+.05)}

  // ----- Musique : chill-hop solaire en ré majeur, 96 BPM, morceau de 32 mesures qui évolue -----
  // Intro (4) → A (8) → B avec refrain (8) → A' mélodie variée (8) → pause (4), puis ça recommence avec d'autres variations
  const BPM=96,STEP=60/BPM/4,SWING=.14;
  const CH={D:[[50,54,57,61],38],Bm:[[50,54,57,59],35],Em:[[52,55,59,62],40],A:[[52,55,57,61],45],
            G:[[50,54,55,59],43],Fm:[[52,54,57,61],42],As:[[50,52,55,57],45]};
  const SA=['D','Bm','Em','A','D','Bm','Em','A'],SB=['G','Fm','Em','As','G','Fm','Bm','A'];
  const FORM=[...SA.slice(0,4),...SA,...SB,...SA,...SB.slice(4)].map((c,i)=>({c,sec:i<4?'intro':i<12?'A':i<20?'B':i<28?'A2':'brk'}));
  const PENTA=[62,64,66,69,71,74,76,78,81];
  const RHY=[[1,0,0,1,0,0,1,0,0,0,1,0,1,0,0,0],[1,0,1,0,0,0,1,0,0,1,0,0,0,0,0,0],[0,0,1,0,1,0,0,1,0,0,0,0,1,0,1,0],[1,0,0,0,0,0,1,0,1,0,1,0,0,0,0,0]];
  // refrain fixe (mesures 1-2 et 5-6 de la partie B) : c'est lui qu'on retient
  const HOOK={0:74,3:76,6:78,10:76,12:74,18:71,22:69,26:71,28:74};
  let step=0,nextT=0,timer=null,lofi,rev,dly,drumG,cycle=0,melN=5,phrase=null;
  let seed=1;const rnd=()=>{seed=(seed*16807)%2147483647;return(seed-1)/2147483646};
  function startMusic(){
    lofi=ac.createBiquadFilter();lofi.type='lowpass';lofi.frequency.value=2600;lofi.Q.value=.4;lofi.connect(musicG);
    // réverbe générée (pas de fichier)
    rev=ac.createConvolver();const L=ac.sampleRate*2.2,ir=ac.createBuffer(2,L,ac.sampleRate);for(let c=0;c<2;c++){const d=ir.getChannelData(c);for(let i=0;i<L;i++)d[i]=(Math.random()*2-1)*Math.pow(1-i/L,3)}
    rev.buffer=ir;const rg=ac.createGain();rg.gain.value=.35;rev.connect(rg);rg.connect(lofi);
    // écho pour la mélodie
    dly=ac.createDelay(1);dly.delayTime.value=STEP*3;const fb=ac.createGain();fb.gain.value=.32;const df=ac.createBiquadFilter();df.type='lowpass';df.frequency.value=2200;
    dly.connect(df);df.connect(fb);fb.connect(dly);const dg=ac.createGain();dg.gain.value=.4;df.connect(dg);dg.connect(lofi);
    drumG=ac.createGain();drumG.gain.value=.5;drumG.connect(lofi);
    nextT=now()+.1;timer=setInterval(sched,25)}
  function sched(){while(nextT<now()+.15){const sw=(step%2)?STEP*SWING:0;playStep(step,nextT+sw);step++;if(step>=FORM.length*16){step=0;cycle++}nextT+=STEP}}
  const out=(n,send)=>{n.connect(lofi);if(send){const s=ac.createGain();s.gain.value=send;n.connect(s);s.connect(rev)}};
  // piano électrique (petite synthèse FM)
  function ep(n,t,dur,vol){const f=mtof(n),c=ac.createOscillator(),m=ac.createOscillator(),mg=ac.createGain(),g=ac.createGain();
    c.frequency.value=f;m.frequency.value=f;mg.gain.setValueAtTime(f*1.4,t);mg.gain.exponentialRampToValueAtTime(f*.15,t+.35);m.connect(mg);mg.connect(c.frequency);
    g.gain.setValueAtTime(0,t);g.gain.linearRampToValueAtTime(vol,t+.006);g.gain.exponentialRampToValueAtTime(vol*.3,t+.45);g.gain.exponentialRampToValueAtTime(.0001,t+dur);
    c.connect(g);out(g,.5);c.start(t);m.start(t);c.stop(t+dur+.05);m.stop(t+dur+.05)}
  function pad(notes,t,dur,vol){const f=ac.createBiquadFilter();f.type='lowpass';f.frequency.value=900;const g=ac.createGain();
    g.gain.setValueAtTime(0,t);g.gain.linearRampToValueAtTime(vol,t+.9);g.gain.setValueAtTime(vol,t+dur-.4);g.gain.linearRampToValueAtTime(0,t+dur);f.connect(g);out(g,.7);
    for(const n of notes)for(const d of[-7,7]){const o=ac.createOscillator();o.type='sawtooth';o.frequency.value=mtof(n+12);o.detune.value=d;o.connect(f);o.start(t);o.stop(t+dur+.05)}}
  function bass(n,t,dur,vol){const o=ac.createOscillator(),o2=ac.createOscillator(),g=ac.createGain();o.type='sine';o2.type='triangle';o.frequency.value=mtof(n);o2.frequency.value=mtof(n);
    const g2=ac.createGain();g2.gain.value=.3;o2.connect(g2);g2.connect(g);o.connect(g);env(g,t,.008,vol,dur);out(g,0);o.start(t);o2.start(t);o.stop(t+dur+.05);o2.stop(t+dur+.05)}
  function lead(n,t,dur,vol){const o=ac.createOscillator(),g=ac.createGain(),f=ac.createBiquadFilter();o.type='triangle';o.frequency.value=mtof(n);f.type='lowpass';f.frequency.value=3000;
    const v=ac.createOscillator(),vg=ac.createGain();v.frequency.value=5;vg.gain.value=6;v.connect(vg);vg.connect(o.detune);
    env(g,t,.01,vol,dur);o.connect(f);f.connect(g);out(g,.3);const s=ac.createGain();s.gain.value=.6;g.connect(s);s.connect(dly);o.start(t);v.start(t);o.stop(t+dur+.05);v.stop(t+dur+.05)}
  function kick(t,v){const o=ac.createOscillator(),g=ac.createGain();o.frequency.setValueAtTime(130,t);o.frequency.exponentialRampToValueAtTime(45,t+.12);env(g,t,.003,v,.3);o.connect(g);g.connect(drumG);o.start(t);o.stop(t+.35)}
  function snare(t,v){const s=ac.createBufferSource(),f=ac.createBiquadFilter(),g=ac.createGain();s.buffer=noiseBuf;f.type='bandpass';f.frequency.value=2200;f.Q.value=.7;env(g,t,.002,v,.16);
    s.connect(f);f.connect(g);g.connect(drumG);const r=ac.createGain();r.gain.value=.5;g.connect(r);r.connect(rev);s.start(t,Math.random());s.stop(t+.2);
    const o=ac.createOscillator(),og=ac.createGain();o.frequency.setValueAtTime(220,t);o.frequency.exponentialRampToValueAtTime(160,t+.05);env(og,t,.002,v*.4,.07);o.connect(og);og.connect(drumG);o.start(t);o.stop(t+.1)}
  function hat(t,v,open){const s=ac.createBufferSource(),f=ac.createBiquadFilter(),g=ac.createGain();s.buffer=noiseBuf;f.type='highpass';f.frequency.value=7500;env(g,t,.001,v,open?.22:.035);s.connect(f);f.connect(g);g.connect(drumG);s.start(t,Math.random());s.stop(t+.3)}
  function newPhrase(ch){const r=RHY[Math.floor(rnd()*RHY.length)],r2=RHY[Math.floor(rnd()*RHY.length)],notes={};const tones=CH[ch][0].map(n=>n%12);
    let k=melN;for(let i=0;i<32;i++){if(!(i<16?r[i]:r2[i-16]))continue;k=Math.max(2,Math.min(PENTA.length-1,k+[-2,-1,-1,1,1,2][Math.floor(rnd()*6)]));notes[i]=PENTA[k]}
    const last=Math.max(...Object.keys(notes).map(Number));let best=0,bd=99;PENTA.forEach((p,j)=>{if(tones.includes(p%12)&&Math.abs(j-k)<bd){bd=Math.abs(j-k);best=j}});notes[last]=PENTA[best];melN=best;return notes}
  function playStep(s,t){const bar=s>>4,i=s&15,F=FORM[bar],[notes,root]=CH[F.c],sec=F.sec,full=hype&&sec!=='intro'&&sec!=='brk';
    if(i===0&&bar===0)seed=cycle*7919+13;
    const vel=.85+Math.random()*.3;
    // nappe : toujours là, douce
    if(i===0)pad(notes,t,STEP*16+.3,sec==='brk'||sec==='intro'?.05:.028);
    // piano électrique
    if(i===0)notes.forEach((n,k)=>ep(n,t+k*.012,1.6,.07*vel));
    if(sec!=='intro'&&(i===6||i===11&&(bar%2===1||full)))notes.forEach((n,k)=>ep(n+(k===0?12:0),t,.35,.04*vel));
    // basse
    if(sec!=='intro'&&sec!=='brk'||hype&&sec==='brk'){const pat={0:[0,.5],6:[0,.22],8:[7,.2],10:[0,.25],14:[12,.15]};const b=pat[i];if(b&&(i!==8||bar%2))bass(root+b[0],t,b[1]+.12,.5*vel)}
    // mélodie : refrain fixe en B, phrases variées en A'
    if(i===0&&bar%2===0)phrase=sec==='A2'||sec==='A'&&cycle>0?newPhrase(F.c):null;
    if(sec==='B'){const bi=(bar-12)%4,j=bi*16+i;if(bi<2&&HOOK[j])lead(HOOK[j]+(bar>=16?(j===28?-3:0):0),t,.5,.09)}
    else if(phrase&&(hype||sec==='A2')){const n=phrase[(bar%2)*16+i];if(n)lead(n,t,.4,.075*vel)}
    // batterie
    const dv=full?1:.0;
    if(full){if(i===0||i===10||(i===7&&bar%4===3))kick(t,.8*vel);
      if(i===4||i===12)snare(t,.32*vel);if(i===15&&Math.random()<.2)snare(t,.08);
      if(bar%8===7&&i>=12)snare(t,.12+(i-12)*.05)}
    if(sec!=='intro'){if(i%2===0)hat(t,(i%4===2?.09:.05)*(full?1:.6),full&&i===14&&bar%2===1);else if(full&&Math.random()<.5)hat(t,.03)}
    else if(i===4||i===12)hat(t,.04)}

  // ----- Effets -----
  const S={
    unlock(){if(!init())return;if(ac.state==='suspended')ac.resume()},
    cycle(){mode=(mode+1)%3;try{localStorage.setItem('zak.sound',mode)}catch(e){}applyMode();return mode},
    get mode(){return mode},
    setHype(v){hype=v;if(lofi)lofi.frequency.setTargetAtTime(v?5000:2400,now(),.6)},
    click(){if(!ac)return;const t=now();tone(sfxG,'square',880,t,.05,.12,1320)},
    grab(){if(!ac)return;const t=now();noise(sfxG,t,.06,.25,'bandpass',3000,1800,2)},
    fold(){if(!ac)return;const t=now();noise(sfxG,t,.12,.5,'bandpass',1200,5000,1.5);noise(sfxG,t+.1,.05,.4,'highpass',4000);tone(sfxG,'triangle',520,t+.1,.12,.25,780)},
    err(){if(!ac)return;const t=now();tone(sfxG,'sawtooth',180,t,.12,.15,120);tone(sfxG,'sawtooth',150,t+.12,.16,.15,100)},
    tick(){if(!ac)return;tone(sfxG,'triangle',1500,now(),.03,.08)},
    wing(){if(!ac)return;const t=now();noise(sfxG,t,.25,.3,'bandpass',600,2400,2)},
    aim(p){if(!ac)return;if(!aimO){aimO=ac.createOscillator();const g=ac.createGain();aimO._g=g;aimO.type='triangle';g.gain.value=0;aimO.connect(g);g.connect(sfxG);aimO.start()}
      aimO.frequency.setTargetAtTime(200+p*700,now(),.03);aimO._g.gain.setTargetAtTime(.04+p*.08,now(),.03)},
    aimStop(){if(aimO){const o=aimO;aimO=null;o._g.gain.setTargetAtTime(0,now(),.02);o.stop(now()+.15)}},
    launch(p){if(!ac)return;const t=now();S.aimStop();noise(sfxG,t,.45,.6,'bandpass',400,3000+p*3000,1.2);tone(sfxG,'square',300,t,.15,.12,900+p*600)},
    wind(v){if(!ac)return;if(!windN){const s=ac.createBufferSource(),f=ac.createBiquadFilter(),g=ac.createGain();s.buffer=noiseBuf;s.loop=true;f.type='bandpass';f.Q.value=.8;g.gain.value=0;s.connect(f);f.connect(g);g.connect(sfxG);s.start();windN={s,f,g}}
      windN.f.frequency.setTargetAtTime(300+v*90,now(),.1);windN.g.gain.setTargetAtTime(Math.min(.35,.05+v*.022),now(),.1)},
    windStop(){if(windN){const w=windN;windN=null;w.g.gain.setTargetAtTime(0,now(),.08);w.s.stop(now()+.4)}},
    boost(){if(!ac)return;const t=now();[72,76,79,84].forEach((n,i)=>tone(sfxG,'square',mtof(n),t+i*.05,.12,.16));noise(sfxG,t,.3,.25,'highpass',2000,8000)},
    thermal(){if(!ac)return;const t=now();for(let i=0;i<6;i++)tone(sfxG,'sine',mtof(79+i*2),t+i*.06,.25,.1)},
    mile(n){if(!ac)return;const t=now(),b=Math.min(24,n/10*2);tone(sfxG,'triangle',mtof(84+b),t,.1,.13);if(n%50===0){tone(sfxG,'square',mtof(88+b),t+.08,.25,.12)}},
    land(){if(!ac)return;const t=now();S.windStop();tone(sfxG,'sine',120,t,.25,.6,45);noise(sfxG,t,.25,.4,'lowpass',800,150)},
    record(){if(!ac)return;const t=now();[72,76,79,84,79,84,88].forEach((n,i)=>{tone(sfxG,'square',mtof(n),t+i*.09,i===6?.5:.12,.14);tone(sfxG,'triangle',mtof(n-12),t+i*.09,.15,.1)});noise(sfxG,t+.55,.6,.2,'highpass',6000)},
    flame(){if(!ac)return;const t=now();noise(sfxG,t,.9,.45,'lowpass',600,2400,.7);noise(sfxG,t,.25,.3,'bandpass',300,1200,2);tone(sfxG,'sawtooth',110,t,.4,.12,220)},
    rocket(){if(!ac)return;const t=now();noise(sfxG,t,1.3,.6,'bandpass',200,4000,.8);tone(sfxG,'square',160,t,.9,.14,1200);[60,64,67,72].forEach((n,i)=>tone(sfxG,'triangle',mtof(n+12),t+.15+i*.07,.15,.12))},
    calm(){if(!ac)return;const t=now();[79,83,86,91].forEach((n,i)=>tone(sfxG,'sine',mtof(n),t+i*.09,.9,.1));noise(sfxG,t,.6,.12,'highpass',3000,800)},
    star(i){if(!ac)return;tone(sfxG,'triangle',mtof(81+i*4),now(),.2,.18);tone(sfxG,'sine',mtof(93+i*4),now(),.25,.08)}
  };
  return S})();
