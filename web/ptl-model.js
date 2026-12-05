/* Xaiver's local PureTimeline interchange model. Data only: no game, script or IPC execution. */
(() => {
  const syncs = {
    None:'無同步', InCombat:'進入戰鬥', CastStart:'開始讀條', ActionEffect:'技能判定', Weather:'天氣',
    ChatLog:'聊天紀錄', Countdown:'倒數', ActorControl:'角色事件', AddedCombatant:'新增戰鬥成員',
    NpcYell:'NPC 喊話', Lua:'Lua 事件', Manual:'手動'
  };
  const nodes = {
    serial:'依序', parallel:'並行', condition:'條件', action:'動作', branch:'分支',
    delay:'延遲', csharprunningaction:'C# 持續動作'
  };
  // Interchange field keys, with Xaiver labels. Advanced or vendor keys can be
  // edited as JSON without losing unknown fields on round-trip.
  const conditions = {
    caststart:['讀條','ActionId:#','Regex','Immediate:?'], hasbufffriendly:['友方狀態','BuffId:#','Target','Negate:?'],
    BuffTimeFriendly:['友方狀態剩餘時間','BuffId:#','Target','Mode','Value:#','Immediate:?'], incombat:['戰鬥狀態'],
    actioneffect:['技能判定','ActionId:#','Regex','Params.sourceMode','Params.targetMode','Immediate:?'],
    SkillCooldown:['技能冷卻','ActionId:#','Mode','Value:#','Immediate:?'], weather:['天氣','ActionId:#','Immediate:?'],
    chatlog:['聊天觸發','Regex','Immediate:?'], instancecontenttext:['台詞','Params.textId:#'],
    TargetSelectable:['目標可選取','ActionId:#','Value:#','Immediate:?'],
    playerposition:['自身位置','Params.mode','Params.compare','Params.value:#','Params.x:#','Params.y:#','Params.z:#','Params.range:#','Params.ignoreY:?'],
    timelinerole:['職能','Params.role'], selfjob:['職業','Params.mode','Params.job','Params.category'],
    TimelineVariable:['變數','Params.name','Params.compare','Params.value:#'], csharpcondition:['C# 條件','Script']
  };
  const skill = ['ActionId:#','SkillType','Target'];
  const target = ['TargetDataId:#','TargetName','TargetNearest:?'];
  const coord = ['PositionX:#','PositionY:#','PositionZ:#'];
  const actions = {
    triggerqt:['快捷設定','Qt','Enabled:?'], BatchTriggerQt:['批次快捷設定','QtStates:*'],
    enqueueskill:['技能佇列',...skill,'HighPriority:?',...target], enqueueskillgroup:['技能組','Skills:*','HighPriority:?'],
    forceuseskill:['強制使用技能',...skill,...target], enqueuelocation:['位置技能佇列',...skill,...coord],
    forceuselocation:['強制位置技能',...skill,...coord], teleporttoposition:['傳送位置',...coord],
    greenmovetoposition:['移動位置',...coord,'Params.replacePath:?','Params.ignoreY:?'],
    usepotion:['爆發藥','Mode'], clearallqueues:['清空佇列'], settarget:['設定目標','TargetMode',...target],
    executecommand:['遊戲指令','Params.command'], headingcontrol:['面向','Params.mode','Params.angleDegrees:#',...coord],
    settargetselectormode:['目標選擇模式','Params.mode'], toggleacr:['切換循環','Message'],
    SetTimelineVariable:['設定時間軸變數','Params.name','Params.mode','Params.value:#'], customlog:['自訂紀錄','Message'],
    showhint:['顯示提示','Message','Duration:#','Mode'], csharpaction:['C# 動作','Script'],
    'xszbox.pr.preset_skill':['外部預設技能','Params.role','Params.preset','Params.skillId'],
    'xszbox.pr.role_skill':['外部職能技能','Params.role','Params.skillId','Params.useTarget:?'],
    'xszbox.pr.role_position':['外部職能位置','Params.role','Params.mode','Params.x:#','Params.y:#','Params.z:#','Params.durationMs:#']
  };
  const skillTypes={Gcd:"GCD",OffGcd:"oGCD",Always:"不限",Item:"物品",LimitBreak:"極限技"};
  const initialNames = {
    9:'先鋒劍', 141:'火炎', 2872:'熱彈', 2874:'虹吸彈', 16497:'自動連弩', 16498:'鑽頭', 16500:'空氣錨',
    25788:'迴轉飛鋸', 36981:'掘地飛輪', 36982:'全金屬爆發', 2878:'野火', 17209:'超荷'
  };
  const guid = () => globalThis.crypto.randomUUID?.() ?? [...globalThis.crypto.getRandomValues(new Uint8Array(16))]
    .map((x,i)=> (i===6?(x&15)|64:i===8?(x&63)|128:x).toString(16).padStart(2,'0'))
    .join('').replace(/^(........)(....)(....)(....)(............)$/,'$1-$2-$3-$4-$5');
  const ms = x => Math.round(x * 1000);
  const weaveLimit = seconds => ms(seconds)<2050?1:2;
  const num = x => typeof x === 'number' && Number.isFinite(x);
  const record = x => x && typeof x === 'object' && !Array.isArray(x);
  const sort = (a,b) => a.Time - b.Time || String(a.Guid).localeCompare(String(b.Guid));
  const guidEquals = (a,b) => typeof a==='string' && typeof b==='string' && a.toLowerCase()===b.toLowerCase();
  const functional = d => d.Anchors.filter(x => !x.IsCommentAnchor && !x.IsTechnicalAnchor).sort(sort);
  const sync = Type => ({Type, Params:{}, MatchTime:null, JumpTargetTime:null, IsForceJump:false, WindowBefore:0, WindowAfter:0});
  const anchor = (time=0, name='新錨點', type='None') => ({
    Guid:guid(), Name:name, Time:time, IsPhaseAnchor:false, IsEndAnchor:false, IsCommentAnchor:false,
    IsTechnicalAnchor:false, Enabled:true, Sync:sync(type)
  });
  const newDocument = () => ({Version:1, Meta:{Name:'未命名時間軸',JobId:0,TerritoryId:0}, Variables:[],
    Anchors:[anchor(0,'進戰','InCombat'),{...anchor(60,'結束'),IsEndAnchor:true}],Entries:[]});
  function sample() {
    const d=newDocument();
    d.Meta.Name='Xaiver PR｜讀條同步與技能提示';
    d.Meta.Remark='只示範提示。900001 是示意讀條 ID，使用前換成副本的真實 ID。';
    const pull=d.Anchors[0], end=d.Anchors[1];
    pull.Guid='00000000-0000-4000-8000-000000000001';
    end.Guid='00000000-0000-4000-8000-000000000003';
    const mid={...anchor(15,'示範讀條','CastStart'),Guid:'00000000-0000-4000-8000-000000000002'};
    Object.assign(mid.Sync,{Params:{ActionId:'900001'},WindowBefore:2,WindowAfter:3});
    d.Anchors.splice(1,0,mid);
    d.Entries=[
      {Guid:'00000000-0000-4000-8000-000000000010',Name:'進戰提示',StartAnchorGuid:pull.Guid,Offset:1,Enabled:true,
        EntryGroup:{...makeNode('action',1),Actions:[{Type:'showhint',Message:'開場：確認增益與技能。'}]}},
      {Guid:'00000000-0000-4000-8000-000000000011',Name:'機工士工具提示',StartAnchorGuid:mid.Guid,Offset:1.5,Enabled:true,
        EntryGroup:{...makeNode('serial',2),Children:[
          {...makeNode('action',3),Actions:[{Type:'showhint',Message:'讀條已對齊，照情境手動安排技能。'}]},
          {...makeNode('delay',4),DelayMs:250},
          {...makeNode('action',5),Actions:[{Type:'enqueueskillgroup',Skills:[
            {ActionId:16498,SkillType:'Gcd',Target:'Target'},
            {ActionId:2878,SkillType:'OffGcd',Target:'Target'}]}]}]}}
    ];
    return d;
  }
  function nativeBlank() {
    return {schemaVersion:1,title:'Xaiver 原生時間軸',Meta:{JobId:0,TerritoryId:0},durationSeconds:45,events:[]};
  }
  function nativeSample() {
    const d=nativeBlank();
    d.title='Xaiver 機工士｜倒數與前三個 GCD';d.Meta.JobId=31;d.durationSeconds=12;
    d.countdown=[{name:'手動整備',secondsRemaining:4}];
    d.opener=[
      {gcd:'空氣錨',gcdSeconds:2.5,actionId:16500,weaves:[{name:'野火提示',offsetSeconds:.7,actionId:2878}]},
      {gcd:'鑽頭',gcdSeconds:2.5,actionId:16498},
      {gcd:'迴轉飛鋸',gcdSeconds:2.5,actionId:25788}
    ];
    d.events=[{id:'handoff',name:'回到一般循環',category:'manual',startSeconds:7.5,durationSeconds:.5}];
    return d;
  }
  function nativeShape(d) {
    if(!record(d)||d.schemaVersion!==1)throw new Error('Xaiver 原生 JSON 的 schemaVersion 必須是 1。');
    if(d.Meta!=null&&!record(d.Meta))throw new Error('Meta 必須是物件。');
    if(d.executeOpener!==undefined&&typeof d.executeOpener!=='boolean')throw new Error('executeOpener 必須是布林值。');
    let total=0;
    for(const key of ['events','opener','countdown']) {
      if(d[key]===undefined)continue;
      if(!Array.isArray(d[key])||d[key].some(x=>!record(x)))throw new Error(key+' 必須是物件陣列。');
      total+=d[key].length;
    }
    for(const slot of d.opener??[]) {
      if(slot.weaves===undefined)continue;
      if(!Array.isArray(slot.weaves)||slot.weaves.some(x=>!record(x)))throw new Error('插技須為物件陣列。');
      total+=slot.weaves.length;
    }
    if(total>300)throw new Error('原生編輯最多處理 300 個項目。');
    return d;
  }
  function nativeErrors(d) {
    const errors=[];
    try{nativeShape(d);}catch(e){return [e.message];}
    const validName=x=>typeof x==='string'&&x.trim().length>0;
    const validId=x=>(typeof x==='number'||typeof x==='string'&&/^\d+$/.test(x))&&Number.isInteger(Number(x))&&Number(x)>0&&Number(x)<1_000_000;
    const validScope=x=>x==null||((typeof x==='number'||typeof x==='string'&&/^\d+$/.test(x))&&
      Number.isInteger(Number(x))&&Number(x)>=0&&Number(x)<4_294_967_296);
    if(!validName(d.title)&&!validName(d.Meta?.Name))errors.push('請填寫標題。');
    if(!num(d.durationSeconds)||d.durationSeconds<=0||d.durationSeconds>3600)errors.push('長度須大於 0，不超過 3600 秒。');
    if(!validScope(d.Meta?.JobId)||!validScope(d.Meta?.TerritoryId))errors.push('職業 ID 與區域 ID 須為非負整數。');
    if(!d.opener?.length&&!d.events?.length)errors.push('至少需要一個提示或 GCD。');
    const run=d.executeOpener===true;
    if(run&&(!validId(d.Meta?.JobId)||!d.opener?.length))errors.push('起手設定需要指定職業與 GCD。');
    let start=0, potions=0;
    if((d.countdown?.length??0)>20)errors.push('倒數最多 20 筆。');
    for(const [i,n] of (d.countdown??[]).entries()){
      if(!validName(n.name)||!num(n.secondsRemaining)||ms(n.secondsRemaining)<=0||n.secondsRemaining>120)
        errors.push('倒數 #'+(i+1)+'：需要名稱及 0 到 120 秒內的正數。');
      if(run){
        if(num(n.secondsRemaining)&&ms(n.secondsRemaining)<=50)errors.push('倒數 #'+(i+1)+'：自動起手距進戰須大於 0.05 秒。');
        if(n.itemId!=null && n.actionId!=null)
          errors.push('倒數 #'+(i+1)+'：只能指定技能或物品其中一項。');
        if(n.itemId!=null && !validId(n.itemId))
          errors.push('倒數 #'+(i+1)+'：物品 ID 不正確。');
        if(validId(n.itemId))potions++;
        else if(!validId(n.actionId))errors.push('倒數 #'+(i+1)+'：需要有效的技能或物品 ID。');
      }
    }
    if(potions>1)errors.push('起手倒數最多一個爆發藥。');
    for(const [i,slot] of (d.opener??[]).entries()){
      const label='GCD '+(i+1), length=ms(slot.gcdSeconds);
      start+=length;
      if(!validName(slot.gcd)||!num(slot.gcdSeconds)||length<500||length>10000||start>ms(d.durationSeconds))
        errors.push(label+'：需有名稱，公冷為 0.5–10 秒且不得超過整體長度。');
      if(run&&!validId(slot.actionId))errors.push(label+'：缺有效技能 ID。');
      const max=weaveLimit(slot.gcdSeconds);
      if((slot.weaves?.length??0)>max)errors.push(label+'：這格最多 '+max+' 筆插技。');
      let prev=0;
      for(const w of slot.weaves??[]){
        const offset=ms(w.offsetSeconds);
        if(!validName(w.name)||!num(w.offsetSeconds)||offset<=prev||offset>=length)
          errors.push(label+'：插技需要名稱，偏移須遞增且落在當格公冷內。');
        if(run&&!validId(w.actionId))errors.push(label+'：插技缺有效技能 ID。');
        prev=offset;
      }
    }
    for(const [i,e] of (d.events??[]).entries()){
      if(!validName(e.name)||!num(e.startSeconds)||e.startSeconds<0||!num(e.durationSeconds)||ms(e.durationSeconds)<=0||
         ms(e.startSeconds)+ms(e.durationSeconds)>ms(d.durationSeconds))
        errors.push('提示 #'+(i+1)+'：名稱、開始秒數與持續時間必須有效。');
    }
    return errors;
  }
  function maxNodeId(d) {
    let max=0;
    function walk(n) { if (!n) return; if (Number.isSafeInteger(n.Id)) max=Math.max(max,n.Id);
      for(const c of n.Children ?? []) walk(c); }
    for(const e of d.Entries) walk(e.EntryGroup ?? e.EntryGroupDef);
    return max;
  }
  function makeNode(type, id) {
    const n={Id:id,Type:type,Name:nodes[type],Enabled:true};
    if (['serial','parallel'].includes(type)) n.Children=[];
    if (type==='condition') Object.assign(n,{Mode:'wait',UseAndLogic:true,Conditions:[]});
    if (type==='action') n.Actions=[];
    if (type==='delay') n.DelayMs=1000;
    if (type==='branch') Object.assign(n,{UseAndLogic:true,Conditions:[],Children:[
      {...makeNode('serial',id+1),Name:'條件成立'},{...makeNode('serial',id+2),Name:'條件不成立'}]});
    if (type==='csharprunningaction') Object.assign(n,{Duration:0,Script:''});
    return n;
  }
  function copyBranch(value,d) {
    const n=structuredClone(value); let id=maxNodeId(d);
    const visit=x=>{x.Id=++id; for(const c of x.Children ?? []) visit(c);};
    visit(n);return n;
  }
  function readField(value,key) {
    if(!record(value))return undefined;
    return Object.hasOwn(value,key) ? value[key] : value[key[0].toLowerCase()+key.slice(1)];
  }
  function syncIds(sync) {
    const param=readField(sync,'Params');
    const raw=[readField(param,'ActionId'),readField(param,'Regex'),readField(sync,'ActionId'),readField(sync,'Regex')]
      .find(x=>(typeof x==='string'||typeof x==='number')&&String(x).trim()&&String(x)!=='0');
    const parts=raw===undefined?[]:String(raw).split('|').map(x=>x.trim());
    return parts.length>0&&parts.length<=30&&parts.every(x=>/^\d+$/.test(x)&&Number(x)>0&&Number(x)<=4_294_967_295);
  }
  function validDelay(value) {
    if(typeof value==='string'){
      if(!/^[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?$/.test(value.trim()))return false;
      value=Number(value);
    }
    return num(value)&&value>=0&&value<=3_600_000;
  }
  function checkDelays(node,out) {
    if(readField(node,'Enabled')===false)return;
    const type=String(readField(node,'Type')??'').toLowerCase();
    if(type==='delay'&&!validDelay(readField(node,'DelayMs')))
      out.push(`「${readField(node,'Name')??'延遲'}」：延遲毫秒必須是 0–3600000 之間的有效數字。`);
    if(['serial','parallel','action','folder',''].includes(type))
      for(const child of readField(node,'Children')??[])checkDelays(child,out);
  }
  function errors(d) {
    const out=[];
    try{checkShape(d);}catch(e){return [e.message];}
    const fn=functional(d);
    if(fn.length<2) out.push('至少兩個功能錨點。');
    if(fn[0] && (fn[0].Time!==0 || fn[0].Sync?.Type!=='InCombat' || fn[0].Enabled===false))
      out.push('第一個功能錨點必須啟用、時間為 0 且同步為 InCombat。');
    if(fn.length>0 && !fn.at(-1).IsEndAnchor) out.push('最後一個功能錨點必須標記為結束。');
    const keys=new Set(), entryIds=new Set();
    for(const a of d.Anchors) {
      const id=String(a.Guid??'').toLowerCase();
      if(!id || keys.has(id)) out.push('錨點識別碼不可空白或重複。');
      keys.add(id);
      if(!num(a.Time) || a.Time<0 || a.Time>3600) out.push(`「${a.Name}」時間必須介於 0 到 3600 秒。`);
      const s=a.Sync;
      for(const k of ['WindowBefore','WindowAfter','MatchTime','JumpTargetTime'])
        if(s?.[k]!=null && (!num(s[k]) || s[k]<0 || s[k]>3600)) out.push(`「${a.Name}」的 ${k} 不在 0–3600 秒。`);
    }
    for (let i=0;i<fn.length;i++) {
      const a=fn[i];
      if(i && ms(a.Time)<=ms(fn[i-1].Time)) out.push(`「${a.Name}」功能錨點須遞增，精度為 1 毫秒。`);
      if(a.IsEndAnchor && (a.IsPhaseAnchor || i!==fn.length-1)) out.push(`「${a.Name}」不能在中段結束或同時標為階段與結束。`);
      if(i<fn.length-1&&a.Enabled!==false&&String(readField(a.Sync,'Type')??'').toLowerCase()==='caststart'&&!syncIds(a.Sync))
        out.push(`「${a.Name}」：CastStart 需要有效的正整數技能 ID，可用 | 分隔。`);
    }
    for(const e of d.Entries) {
      const id=String(e.Guid??'').toLowerCase();
      if(!id || entryIds.has(id)) out.push('行為組識別碼不可空白或重複。');
      entryIds.add(id);
      const i=fn.findIndex(a=>guidEquals(a.Guid,e.StartAnchorGuid));
      if(i<0 || i===fn.length-1) {out.push(`「${e.Name}」須綁定非結束的功能錨點。`);continue;}
      const span=ms(fn[i+1].Time)-ms(fn[i].Time);
      if(!num(e.Offset)||e.Offset<0||ms(e.Offset)>=span) out.push(`「${e.Name}」偏移須為 0 ≤ Offset < ${span/1000} 秒。`);
      if(e.Enabled!==false&&e.IsEnabled!==false)checkDelays(e.EntryGroup??e.EntryGroupDef,out);
    }
    return out;
  }
  function checkShape(d) {
    if(!record(d)||!record(d.Meta)||!Array.isArray(d.Anchors)||!Array.isArray(d.Entries))
      throw new Error('請選擇包含 Meta、Anchors 和 Entries 的 PR JSON。');
    let total=d.Anchors.length+d.Entries.length;
    const walk=(n,depth)=>{
      if(!record(n)||depth>32||++total>1000) throw new Error('節點格式不正確，或超出 32 層／1000 個節點。');
      for(const k of ['Children','Actions','Conditions']) {
        const items=readField(n,k);
        if(items==null)continue;
        if(!Array.isArray(items)||items.some(x=>!record(x)))throw new Error(`${k} 必須是物件陣列。`);
        if(k!=='Children') {
          total+=items.length;
          if(total>1000)throw new Error('節點格式不正確，或超出 32 層／1000 個項目。');
        }
      }
      for(const c of readField(n,'Children')??[]) walk(c,depth+1);
    };
    if(d.Anchors.some(a=>!record(a)||(a.Sync!=null&&!record(a.Sync)))||total>1000) throw new Error('錨點格式無效或超出上限。');
    for(const e of d.Entries) { if(!record(e)) throw new Error('行為組格式無效。'); walk(e.EntryGroup??e.EntryGroupDef,0); }
    return d;
  }
  function catalog(raw, existing=initialNames) {
    if(!record(raw)) throw new Error('技能名稱表須為 ID → 名稱或 ID → { n: 名稱 } 的 JSON。');
    const map={...existing};
    for(const [id,x] of Object.entries(raw)) {
      if(!/^[1-9]\d{0,9}$/.test(id)) continue;
      const name=typeof x==='string'?x:x?.n??x?.Name;
      if(typeof name==='string'&&name.trim()) map[id]=name.trim().slice(0,120);
    }
    return map;
  }
  // Prototype keys are not used by the fixed specs and are never accepted as a field path.
  function set(o,path,value) {
    const parts=path.split('.');
    if(parts.some(k=>['__proto__','prototype','constructor'].includes(k))) throw new Error('不支援的欄位。');
    for(const k of parts.slice(0,-1)) {if(!record(o[k]))o[k]={};o=o[k];}
    o[parts.at(-1)]=value;
  }
  const get=(o,path)=>path.split('.').reduce((a,k)=>a?.[k],o);
  globalThis.XaiverPtl={syncs,nodes,conditions,actions,skillTypes,anchor,sync,newDocument,sample,nativeBlank,nativeSample,nativeShape,nativeErrors,weaveLimit,makeNode,maxNodeId,copyBranch,catalog,errors,checkShape,functional,guid,guidEquals,sort,set,get};
})();
