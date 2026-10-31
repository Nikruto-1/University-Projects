import test from 'node:test';
import assert from 'node:assert/strict';

const base = (process.env.TECH_BASE_URL || 'http://127.0.0.1:5059').replace(/\/$/, '');
let requests = 0;
async function request(path, body, options = {}) {
  requests++;
  const response = await fetch(`${base}/${path}`, {
    signal: AbortSignal.timeout(30000),
    ...(body === undefined ? {} : { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) }),
    ...options
  });
  const raw = await response.text();
  let json;
  try { json = JSON.parse(raw); } catch { /* Static resources are intentionally not JSON. */ }
  return { response, json, raw };
}
const configResponse = await request('api/config');
assert.equal(configResponse.response.status, 200);
const config = configResponse.json;
const defaults = () => structuredClone(config.defaultRequest);
const almost = (actual, expected, tolerance = 1e-12) => assert.ok(Math.abs(actual - expected) <= tolerance, `${actual} ≠ ${expected}`);
async function recommend(body) {
  const result = await request('api/recommend', body);
  assert.equal(result.response.status, 200, result.raw);
  return result.json;
}

// This independent oracle uses only public configuration values and the documented equations.
// It does not invoke or reproduce the server's implementation structure.
function oracle(body) {
  const p = body.preferenceMatrix[config.profiles.findIndex(profile => profile.id === body.profileId)];
  const prior = config.resources.reduce((n, resource) => n + resource.positiveVotes, 0)
    / config.resources.reduce((n, resource) => n + resource.totalVotes, 0);
  const algorithm = body.coldStart ? 'popularity' : body.algorithm;
  return config.resources.filter(resource => !body.excludedResourceIds.includes(resource.id)).map(resource => {
    const denominator = resource.weights.reduce((a, b) => a + b, 0);
    const preference = resource.weights.reduce((sum, weight, index) => sum + weight * p[index], 0) / denominator;
    const content = (preference - 1) / 4;
    const popularity = (resource.positiveVotes + 10 * prior) / (resource.totalVotes + 10);
    const score = algorithm === 'content' ? content : algorithm === 'popularity' ? popularity : (1 - body.alpha) * content + body.alpha * popularity;
    return { id: resource.id, preference, content, popularity, score };
  }).sort((a, b) => b.score - a.score || (a.id < b.id ? -1 : a.id > b.id ? 1 : 0)).slice(0, body.topN);
}
function verify(body, actual) {
  assert.equal(actual.algorithm, body.algorithm);
  assert.equal(actual.effectiveAlgorithm, body.coldStart ? 'popularity' : body.algorithm);
  assert.equal(actual.profileId, body.profileId);
  assert.equal(actual.alpha, body.alpha);
  assert.equal(actual.priorWeight, 10);
  assert.deepEqual(actual.preferences, body.preferenceMatrix[config.profiles.findIndex(profile => profile.id === body.profileId)]);
  almost(actual.globalPrior, config.resources.reduce((sum, r) => sum + r.positiveVotes, 0) / config.resources.reduce((sum, r) => sum + r.totalVotes, 0));
  assert.equal(actual.candidateCount, config.resources.length - body.excludedResourceIds.length);
  const expected = oracle(body);
  assert.deepEqual(actual.results.map(result => result.resourceId), expected.map(result => result.id));
  actual.results.forEach((result, index) => {
    assert.equal(result.rank, index + 1);
    assert.ok(result.score >= 0 && result.score <= 1);
    almost(result.score, expected[index].score);
    almost(result.preferenceScore, expected[index].preference);
    almost(result.contentScore, expected[index].content);
    almost(result.popularityScore, expected[index].popularity);
    assert.equal(result.contributions.length, config.categories.length);
    const resource = config.resources.find(resource => resource.id === result.resourceId);
    result.contributions.forEach((contribution, categoryIndex) => {
      assert.equal(contribution.categoryId, config.categories[categoryIndex].id);
      assert.equal(contribution.weight, resource.weights[categoryIndex]);
      assert.equal(contribution.preference, actual.preferences[categoryIndex]);
      almost(contribution.contribution, actual.preferences[categoryIndex] * resource.weights[categoryIndex] / resource.weights.reduce((a, b) => a + b, 0));
    });
    almost(result.contributions.reduce((sum, value) => sum + value.contribution, 0), result.preferenceScore);
  });
}

test('configuration has six C# directions, seven profile types and thirteen bilingual learning blocks', async () => {
  assert.equal(config.schemaVersion, 2);
  assert.deepEqual(config.categories.map(x => x.id), ['web', 'desktop', 'security', 'mobile', 'ml', 'devops']);
  assert.deepEqual(config.profiles.map(x => x.id), ['beginner', 'web-developer', 'desktop-developer', 'security-engineer', 'mobile-developer', 'ml-engineer', 'devops-engineer']);
  assert.deepEqual(config.preferenceMatrix, [[5,3,3,2,2,2],[5,2,2,1,2,3],[2,5,2,1,2,2],[3,2,5,1,2,4],[2,2,2,5,1,2],[2,2,2,1,5,2],[3,1,4,1,2,5]]);
  assert.equal(config.resources.length, 13);
  assert.equal(new Set(config.resources.map(x => x.id)).size, 13);
  for (const category of config.categories) assert.ok(category.name.en && category.name.uk);
  for (const profile of config.profiles) assert.ok(profile.name.en && profile.name.uk && profile.description.en && profile.description.uk);
  for (const resource of config.resources) {
    assert.ok(resource.title.en && resource.title.uk && resource.description.en && resource.description.uk);
    assert.equal(resource.weights.length, 6);
    assert.equal(resource.weights.filter(weight => weight === 1).length, resource.trackId === null ? 6 : 1);
    assert.ok(resource.weights.every(weight => [0, 0.5, 1].includes(weight)));
    assert.ok(Number.isInteger(resource.positiveVotes) && resource.positiveVotes >= 0 && resource.positiveVotes <= resource.totalVotes);
  }
  for (const category of config.categories) assert.equal(config.resources.filter(x => x.trackId === category.id).length, 2);
  almost(config.model.globalPrior, config.resources.reduce((sum,r) => sum+r.positiveVotes,0) / config.resources.reduce((sum,r) => sum+r.totalVotes,0));
  assert.equal(config.model.priorWeight, 10);
  assert.match(config.model.assumptions.en, /synthetic/);
  const health = await request('api/health');
  assert.equal(health.response.status, 200);
  assert.equal(health.json.status, 'ok');
});

test('synthetic ratings R are a distinct read-only users-by-items concept example with unknown values', async () => {
  const ratings = config.exampleRatings;
  assert.deepEqual(ratings.users.map(user => user.id), ['U01','U02','U03','U04','U05','U06','U07']);
  assert.deepEqual(ratings.users.map(user => user.profileId), config.profiles.map(profile => profile.id));
  assert.deepEqual(ratings.resourceIds, config.resources.map(resource => resource.id));
  assert.equal(ratings.values.length, 7);
  assert.ok(ratings.assumptions.en.includes('Synthetic') && ratings.assumptions.uk.includes('не вхід алгоритму'));
  for (const row of ratings.values) {
    assert.equal(row.length, 13);
    const known = row.filter(value => value !== null);
    assert.ok(known.length >= 3 && known.length <= 5);
    assert.ok(known.every(value => Number.isInteger(value) && value >= 1 && value <= 5));
    assert.ok(row.some(value => value === null));
  }
  assert.equal(ratings.values.flat().filter(value => value !== null).length, 33);
  assert.equal(ratings.values.flat().filter(value => value === null).length, 58);
  assert.match(config.model.methodFamily.en, /Knowledge-based/);
  // R is explanatory output. Clients cannot pass it as a hidden scoring input.
  const override = await request('api/recommend', { ...defaults(), exampleRatings: ratings });
  assert.equal(override.response.status, 400);
});

test('all twenty-one profile and algorithm combinations match independent scores, explanations and ranking', async () => {
  for (const profile of config.profiles) {
    for (const algorithm of ['content', 'popularity', 'hybrid']) {
      const body = { ...defaults(), profileId: profile.id, algorithm, topN: 13 };
      verify(body, await recommend(body));
    }
  }
  const defaultResult = await recommend(defaults());
  verify(defaults(), defaultResult);
  assert.equal(defaultResult.results[0].resourceId, 'aspnet-apis');
  assert.deepEqual(defaultResult, await recommend(defaults()), 'Identical inputs must reproduce identical outputs without random seeds.');
});

test('hybrid endpoints, cold start and exclusions have the documented meaning', async () => {
  for (const alpha of [0, 1]) {
    const hybridBody = { ...defaults(), alpha, topN: 10 };
    const hybrid = await recommend(hybridBody);
    const single = await recommend({ ...hybridBody, algorithm: alpha === 0 ? 'content' : 'popularity' });
    verify(hybridBody, hybrid);
    assert.deepEqual(hybrid.results, single.results);
  }
  const cold = { ...defaults(), coldStart: true, topN: 10 };
  const coldResult = await recommend(cold);
  verify(cold, coldResult);
  const changed = { ...cold, profileId: 'devops-engineer', preferenceMatrix: Array.from({ length: 7 }, () => Array(6).fill(1)), alpha: 0.95 };
  const changedResult = await recommend(changed);
  verify(changed, changedResult);
  assert.deepEqual(coldResult.results.map(x => [x.resourceId, x.score]), changedResult.results.map(x => [x.resourceId, x.score]), 'Cold-start ranking must ignore preferences and alpha.');
  const oneExcluded = { ...defaults(), excludedResourceIds: ['csharp-foundations'] };
  verify(oneExcluded, await recommend(oneExcluded));
  const allExcluded = { ...defaults(), excludedResourceIds: config.resources.map(x => x.id) };
  const empty = await recommend(allExcluded);
  verify(allExcluded, empty);
  assert.deepEqual(empty.results, []);
  assert.equal(empty.candidateCount, 0);
});

test('editable matrix changes results and ties sort by ordinal resource identifier', async () => {
  for (const value of [1, 5]) {
    const body = { ...defaults(), algorithm: 'content', topN: 13, preferenceMatrix: Array.from({ length: 7 }, () => Array(6).fill(value)) };
    const actual = await recommend(body);
    verify(body, actual);
    assert.deepEqual(actual.results.map(x => x.resourceId), config.resources.map(x => x.id).sort());
    assert.ok(actual.results.every(x => x.score === (value - 1) / 4));
  }
  const dataFocused = defaults();
  dataFocused.algorithm = 'content';
  dataFocused.preferenceMatrix[0] = [1, 1, 1, 1, 5, 1];
  const result = await recommend(dataFocused);
  verify(dataFocused, result);
  assert.equal(result.results[0].resourceId, 'mlnet-pipelines');
  assert.equal(result.results[0].score, 1);
  assert.deepEqual(config.preferenceMatrix, defaults().preferenceMatrix, 'Requests must not mutate configuration.');
  const fresh = await request('api/config');
  assert.deepEqual(fresh.json.preferenceMatrix, config.preferenceMatrix);
});

test('strict request validation rejects missing fields, wrong types, malformed data and invalid bounds', async () => {
  const invalid = [];
  for (const key of Object.keys(defaults())) {
    const missing = defaults(); delete missing[key]; invalid.push(missing);
    const nil = defaults(); nil[key] = null; invalid.push(nil);
  }
  for (const profileId of ['other', 'BEGINNER', 1]) invalid.push({ ...defaults(), profileId });
  for (const algorithm of ['collaborative', 'HYBRID', 1]) invalid.push({ ...defaults(), algorithm });
  for (const alpha of [-0.01, 1.01, '0.25', true]) invalid.push({ ...defaults(), alpha });
  for (const topN of [0, 14, 2.5, '5']) invalid.push({ ...defaults(), topN });
  invalid.push({ ...defaults(), coldStart: 'false' });
  invalid.push({ ...defaults(), unknownField: true });
  for (const value of [0, 6, 1.1, '1']) invalid.push({ ...defaults(), preferenceMatrix: Array.from({length:7}, () => [value,2,3,4,5,1]) });
  invalid.push({ ...defaults(), ProfileId: 'beginner' });
  for (const matrix of [[], [[1, 2, 3, 4, 5]], Array(5).fill(null), Array(5).fill([1, 2, 3, 4]), Array(5).fill([1, 2, 3, 4, 5, 5]), Array(5).fill([0, 2, 3, 4, 5]), Array(5).fill([1, 2, 3, 4, 6]), Array(5).fill([1.1, 2, 3, 4, 5]), Array(5).fill(['1', 2, 3, 4, 5]), {}]) invalid.push({ ...defaults(), preferenceMatrix: matrix });
  for (const excludedResourceIds of [['python-foundations', 'python-foundations'], ['unknown'], [null], 'python-foundations', Array(11).fill('python-foundations')]) invalid.push({ ...defaults(), excludedResourceIds });
  for (const body of invalid) {
    const result = await request('api/recommend', body);
    assert.equal(result.response.status, 400, JSON.stringify(body));
    assert.ok(typeof result.json?.error === 'string' && result.json.error.length > 0);
  }
  for (const raw of ['null', '[]', '42', '{', JSON.stringify(defaults()).replace('"alpha":0.25', '"alpha":1e999'), JSON.stringify(defaults()).replace('"alpha":0.25', '"alpha":0.25,"alpha":0.9')]) {
    const result = await request('api/recommend', undefined, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: raw });
    assert.equal(result.response.status, 400, raw);
    assert.ok(result.json?.error);
  }
  const wrongContent = await request('api/recommend', undefined, { method: 'POST', headers: { 'Content-Type': 'text/plain' }, body: JSON.stringify(defaults()) });
  assert.equal(wrongContent.response.status, 400);
  const oversized = await request('api/recommend', undefined, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: ' '.repeat(32769) });
  assert.equal(oversized.response.status, 400);
});

test('static web assets are present under the same relative application root', async () => {
  for (const [path, type] of [['', /text\/html/], ['app.js', /javascript/], ['styles.css', /text\/css/]]) {
    const asset = await request(path);
    assert.equal(asset.response.status, 200, `${path}: ${asset.raw.slice(0, 200)}`);
    assert.match(asset.response.headers.get('content-type'), type);
    assert.ok(asset.raw.length > 100);
  }
});

async function roadmap(body) {
  const result = await request('api/roadmap', body);
  assert.equal(result.response.status, 200, result.raw);
  return result.json;
}
function verifyRoadmap(track, completed, result) {
  const ordered = [...config.roadmap.foundationIds, ...track.nodeIds];
  const completeSet = new Set(completed);
  const nodes = new Map(config.roadmap.nodes.map(node => [node.id,node]));
  assert.equal(result.trackId,track.id);
  assert.equal(result.totalCount,12);
  assert.deepEqual(result.orderedNodes.map(node => node.id),ordered);
  assert.equal(result.completedCount,ordered.filter(id => completeSet.has(id)).length);
  almost(result.progress,result.completedCount/12);
  const expected = ordered.map(id => {
    const unmet = nodes.get(id).prerequisiteIds.filter(pre => !completeSet.has(pre));
    return {id,status:completeSet.has(id)?'completed':unmet.length?'locked':'available',unmetPrerequisiteIds:unmet};
  });
  assert.deepEqual(result.orderedNodes,expected);
  assert.equal(result.nextNodeId,expected.find(node => node.status==='available')?.id ?? null);
}
test('six roadmap DAGs share foundations and enforce real prerequisite ordering', async () => {
  const {nodes,tracks,foundationIds}=config.roadmap;
  assert.equal(nodes.length,42); assert.equal(tracks.length,6); assert.equal(foundationIds.length,6);
  assert.equal(new Set(nodes.map(node=>node.id)).size,42);
  assert.deepEqual(tracks.map(track=>track.id),config.categories.map(category=>category.id));
  const byId=new Map(nodes.map(node=>[node.id,node]));
  const visited=new Set(),visiting=new Set();
  function visit(id){
    assert.ok(byId.has(id),'All prerequisites must exist');
    assert.ok(!visiting.has(id),'Roadmap graph must be acyclic');
    if(visited.has(id))return;
    visiting.add(id);byId.get(id).prerequisiteIds.forEach(visit);visiting.delete(id);visited.add(id);
  }
  for(const node of nodes){
    visit(node.id);assert.ok(node.title.en&&node.title.uk&&node.description.en&&node.description.uk);
    assert.match(node.url,/^https:\/\/learn\.microsoft\.com\//);
    assert.ok(['foundation','core','project'].includes(node.kind));
  }
  for(const track of tracks){
    assert.equal(track.nodeIds.length,6);
    assert.ok(track.nodeIds.every(id=>byId.get(id).trackId===track.id));
    for(const completed of [[],foundationIds,[...foundationIds,...track.nodeIds]]){
      const actual=await roadmap({trackId:track.id,completedNodeIds:completed});
      verifyRoadmap(track,completed,actual);
    }
    const route=[...foundationIds,...track.nodeIds];
    let completed=[];
    for(let step=0;step<route.length;step++){
      const actual=await roadmap({trackId:track.id,completedNodeIds:completed});
      assert.equal(actual.nextNodeId,route[step]);
      assert.equal(actual.orderedNodes.filter(node=>node.status==='available').length,1);
      completed.push(actual.nextNodeId);
    }
  }
  const web=tracks.find(track=>track.id==='web'),mobile=tracks.find(track=>track.id==='mobile');
  const across=[...foundationIds,...web.nodeIds];
  verifyRoadmap(mobile,across,await roadmap({trackId:'mobile',completedNodeIds:across}));
  assert.equal((await roadmap({trackId:'mobile',completedNodeIds:across})).completedCount,6,'Other track completion must not inflate current progress');
});
test('roadmap validation rejects malformed identifiers and impossible progress snapshots',async()=>{
  const invalid=[{},null,[],{trackId:'other',completedNodeIds:[]},{trackId:null,completedNodeIds:[]},{trackId:'web'},
    {trackId:'web',completedNodeIds:null},{trackId:'web',completedNodeIds:'foundation-syntax'},
    {trackId:'web',completedNodeIds:['unknown']},{trackId:'web',completedNodeIds:[null]},
    {trackId:'web',completedNodeIds:['foundation-syntax','foundation-syntax']},
    {trackId:'web',completedNodeIds:['web-project']},
    {trackId:'web',completedNodeIds:['foundation-oop']},
    {trackId:'web',completedNodeIds:Array(43).fill('foundation-syntax')},
    {trackId:'web',completedNodeIds:[],extra:true}];
  for(const body of invalid){
    const result=await request('api/roadmap',body);assert.equal(result.response.status,400,JSON.stringify(body));assert.ok(result.json?.error);
  }
});

test.after(() => console.log(`TECH verification: ${requests} HTTP requests; base=${base}`));
