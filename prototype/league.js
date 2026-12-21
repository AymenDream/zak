// ---------- Ligues hors ligne contre des bots ----------
const LEAGUES=[
  {name:'Papier',      mat:'Feuille simple',     med:30, mult:1,    col:0xffffff,edge:0xff3d7f,css:'#ffffff'},
  {name:'Papier Premium',mat:'Papier épais 120 g',med:45, mult:1.15, col:0xfff1cf,edge:0xffb800,css:'#fff1cf'},
  {name:'Carton',      mat:'Carton et balsa',    med:62, mult:1.32, col:0xd49a5e,edge:0x6b3d14,css:'#d49a5e'},
  {name:'Toile & Alu', mat:'Toile tendue sur alu',med:82, mult:1.52, col:0xcfd9e6,edge:0x22d3ee,css:'#cfd9e6'},
  {name:'Aviation',    mat:'Composite léger',    med:106,mult:1.78, col:0xeef3ff,edge:0x3b5bff,css:'#eef3ff'},
  {name:'Pro Max',     mat:'Fusée de ligne',     med:140,mult:2.15, col:0xffd400,edge:0xff3d7f,css:'#ffd400'}
];
const SEASON=5,UP=3,DOWN=2;
const BOTNAMES=['PlieurFou','Zozo_77','LéaFly','MaxPliage','TurboFeuille','Kenji','Noa.exe','PapierMâché','SkyKid','Inès_Jet','LeBaron','Mamadou','Yuki','CaptainA4','Sacha','Pilou','Rayan.wav','NinaVole','Origami_Lord','Tom','Lina','Bastos','Moussa','ÉlodieX','Kaito','Jade','Victor_V','Amir','Zoé','Hugo42'];
const League=(()=>{
  let st=null;
  const save=()=>{try{localStorage.setItem('zak.league',JSON.stringify(st))}catch(e){}};
  function bots(l){const pool=BOTNAMES.slice().sort(()=>Math.random()-.5);return pool.slice(0,9).map((name,i)=>({name,skill:.62+i*.075+Math.random()*.05,best:0}))}
  function season(l){st={league:l,throwN:0,me:0,bots:bots(l),max:Math.max(l,(st&&st.max)||0)};save()}
  try{st=JSON.parse(localStorage.getItem('zak.league'))}catch(e){}
  if(!st||!Array.isArray(st.bots)||LEAGUES[st.league]==null)season(0);
  function standings(){const rows=st.bots.map(b=>({name:b.name,best:b.best,me:false})).concat([{name:'Toi',best:st.me,me:true}]);
    rows.sort((a,b)=>b.best-a.best||(a.me?-1:1));return rows}
  return{
    get L(){return LEAGUES[st.league]},get max(){return Math.max(st.max||0,st.league)},get idx(){return st.league},get throwN(){return st.throwN},get me(){return st.me},
    standings,rank(){return standings().findIndex(r=>r.me)+1},
    // un lancer du joueur : les bots lancent aussi une fois
    play(d){const L=LEAGUES[st.league];st.throwN++;st.me=Math.max(st.me,d);
      for(const b of st.bots){const s=L.med*b.skill*(.72+Math.random()*.5);b.best=Math.max(b.best,s)}
      save();const rank=this.rank(),end=st.throwN>=SEASON;
      let out=null;if(end)out=rank<=UP&&st.league<LEAGUES.length-1?'up':rank>10-DOWN&&st.league>0?'down':'stay';
      return{rank,end,out}},
    next(out){season(st.league+(out==='up'?1:out==='down'?-1:0))},
    stars(d){const m=LEAGUES[st.league].med;return d>=m*1.4?3:d>=m?2:d>=m*.6?1:0}
  }})();
