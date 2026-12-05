import test from 'node:test';
import assert from 'node:assert/strict';
import '../ptl-model.js';
const M=globalThis.XaiverPtl;
test('offline catalog labels use the documented Machinist action IDs',()=>{
  const expected={2872:'熱彈',2874:'虹吸彈',16497:'自動連弩',16498:'鑽頭',16500:'空氣錨'};
  const labels=M.catalog({});
  for(const [id,name] of Object.entries(expected))assert.equal(labels[id],name);
});
test('native Machinist example binds the named actions to their real IDs',()=>{
  const sample=M.nativeSample();
  assert.deepEqual(sample.opener.map(g=>g.actionId),[16500,16498,25788]);
});
test('PTL guides link to GUIDs independent of hexadecimal case',()=>{
  const doc=M.sample();
  doc.Anchors[1].Guid='a1000000-0000-4000-8000-000000000002';
  doc.Entries[1].StartAnchorGuid=doc.Anchors[1].Guid.toUpperCase();
  assert.deepEqual(M.errors(doc),[]);
});
test('executable countdown cannot silently choose between a skill and an item',()=>{
  const doc=M.nativeSample();doc.executeOpener=true;
  Object.assign(doc.countdown[0],{actionId:2876,itemId:44161});
  assert.match(M.nativeErrors(doc).join(),/只能指定技能或物品其中一項/);
});
test('native scope cannot silently coerce invalid job or territory values',()=>{
  for(const value of [true,'','0x1f',' 31','31.0',4294967296,{}]){
    const d=M.nativeSample();d.Meta.JobId=value;
    assert.match(M.nativeErrors(d).join(),/職業 ID 與區域 ID/);
  }
  const d=M.nativeSample();d.Meta.JobId='31';
  assert.deepEqual(M.nativeErrors(d),[]);
});
test('executeOpener only accepts a boolean, not a silently non-executing string',()=>{
  const d=M.nativeSample();d.executeOpener='true';
  assert.match(M.nativeErrors(d).join(),/executeOpener/);
  d.executeOpener=false;
  assert.deepEqual(M.nativeErrors(d),[]);
});
test('importing a supplemental skill table does not replace existing names with defaults',()=>{
  const existing=M.catalog({16498:'自訂鑽頭顯示'});
  assert.equal(M.catalog({999:{n:'額外技能'}},existing)[16498],'自訂鑽頭顯示');
  assert.equal(M.catalog({16498:'新譯名'},existing)[16498],'新譯名');
});
test('PTL item bound includes non-node action and condition children',()=>{
  const doc=M.sample();
  doc.Entries[0].EntryGroup.Actions=Array.from({length:1000},()=>({Type:'showhint',Message:'提示'}));
  assert.throws(()=>M.checkShape(doc),/1000/);
});
test('countdowns cannot request an executable action inside the final excluded 50 ms',()=>{
  const d=M.nativeSample();d.executeOpener=true;
  Object.assign(d.countdown[0],{actionId:2876,secondsRemaining:.049});
  assert.match(M.nativeErrors(d).join(),/大於 0.05/);
  d.countdown[0].secondsRemaining=.06;
  assert.deepEqual(M.nativeErrors(d),[]);
  d.executeOpener=false;d.countdown[0].secondsRemaining=.02;
  assert.deepEqual(M.nativeErrors(d),[]);
});
test('add-weave control and validation use the same rounded recast boundary',async()=>{
  const {readFile}=await import('node:fs/promises');
  assert.equal(M.weaveLimit(2.0494),1);
  assert.equal(M.weaveLimit(2.0496),2);
  const ui=await readFile(new URL('../ptl-editor.js',import.meta.url),'utf8');
  assert.match(ui,/M\.weaveLimit\(n\.gcdSeconds\)/);
});
test('the end of a countdown window is exclusive',()=>{
  const d=M.nativeSample();d.executeOpener=true;
  Object.assign(d.countdown[0],{actionId:2876,secondsRemaining:.05});
  assert.match(M.nativeErrors(d).join(),/大於 0.05/);
  d.countdown[0].secondsRemaining=.051;
  assert.deepEqual(M.nativeErrors(d),[]);
});
