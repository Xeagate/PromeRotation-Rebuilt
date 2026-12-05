import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import '../ptl-model.js';
const M=globalThis.XaiverPtl;

test('editor specs and shared example are stable',async()=>{
  assert.equal(Object.keys(M.syncs).length,12);
  assert.equal(Object.keys(M.nodes).length,7);
  assert.equal(Object.keys(M.conditions).length,15);
  assert.equal(Object.keys(M.actions).length,23);
  const sample=JSON.parse(await readFile(new URL('../../docs/examples/timeline/xaiver-pr-cast-sync.json',import.meta.url),'utf8'));
  assert.deepEqual(M.checkShape(sample),M.sample());
  assert.deepEqual(M.errors(sample),[]);
});
test('entry offsets are exclusive and optional annotations do not split functional anchors',()=>{
  const d=M.sample();
  d.Anchors.push({...M.anchor(1,'備註'),IsTechnicalAnchor:true});
  assert.deepEqual(M.errors(d),[]);
  d.Entries[0].Offset=15;assert.match(M.errors(d).join(),/15 秒/);
  d.Entries[0].Offset=14.9998;assert.match(M.errors(d).join(),/15 秒/);
  d.Entries[0].Offset=.5;d.Anchors[0].Sync.Type='None';assert.match(M.errors(d).join(),/InCombat/);
  d.Anchors[0].Sync.Type='InCombat';d.Anchors[1].IsEndAnchor=true;assert.match(M.errors(d).join(),/中段/);
});
test('copied subtrees retain data and always remap node IDs',()=>{
  const d=M.sample(),source=d.Entries[1].EntryGroup,clone=M.copyBranch(source,d);
  assert.notEqual(clone.Id,source.Id);
  assert.ok(clone.Children.every((c,i)=>c.Id!==source.Children[i].Id));
  assert.deepEqual(clone.Children.at(-1).Actions,source.Children.at(-1).Actions);
  assert.equal(M.catalog({123:{n:'本機名稱'}})[123],'本機名稱');
  assert.throws(()=>M.set({},'__proto__.x',true));
  assert.throws(()=>M.checkShape({...d,Anchors:[null]}));
});

test('the unified Xaiver editor preserves the native opener format and validates short GCDs',async()=>{
  const native=JSON.parse(await readFile(new URL('../../docs/examples/timeline/xaiver-native-editor-sample.json',import.meta.url),'utf8'));
  assert.deepEqual(M.nativeShape(native),M.nativeSample());
  assert.deepEqual(M.nativeErrors(native),[]);
  assert.notEqual(native.executeOpener,true);
  native.opener[0].gcdSeconds=1.5;
  native.opener[0].weaves.push({name:'第二插技',offsetSeconds:1.5});
  assert.match(M.nativeErrors(native).join(),/最多 1 筆/);
  assert.match(M.nativeErrors(native).join(),/落在當格/);
  native.executeOpener=true;
  native.opener[0].actionId='1e2';
  assert.match(M.nativeErrors(native).join(),/缺有效技能 ID/);
  assert.throws(()=>M.nativeShape(M.sample()));
});

test('editor validation shares the same acceptance fixtures as the game importer',async()=>{
  const fixtures=JSON.parse(await readFile(new URL('../../tests/fixtures/timeline-editor-import-parity.json',import.meta.url),'utf8'));
  assert.ok(fixtures.length>=14);
  for(const fixture of fixtures){
    const doc=JSON.parse(await readFile(new URL('../../docs/examples/timeline/'+fixture.base,import.meta.url),'utf8'));
    for(const [path,value] of Object.entries(fixture.edits)){
      const parts=path.split('/');
      const parent=parts.slice(0,-1).reduce((x,key)=>x[key],doc);
      parent[parts.at(-1)]=value;
    }
    const issues=doc.schemaVersion===1?M.nativeErrors(doc):M.errors(doc);
    assert.equal(issues.length===0,fixture.accepted,fixture.name+': '+issues.join('｜'));
    if(fixture.feedback)assert.ok(issues.join('｜').includes(fixture.feedback),fixture.name);
  }
});

test('Windows project launcher opens the full Xaiver timeline editor',async()=>{
  const command=await readFile(new URL('../../scripts/start-timeline.cmd',import.meta.url),'utf8');
  assert.match(command,/Start-Process 'http:\/\/127\.0\.0\.1:4173\/ptl\.html'/);
});
