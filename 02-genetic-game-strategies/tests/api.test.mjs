import test from 'node:test';
import assert from 'node:assert/strict';

// Run the application first, then: node --test tests/api.test.mjs
// BASE_URL can include the deployed /apps/genetic-game-strategies/ prefix.
const base = (process.env.BASE_URL || 'http://localhost:5056/').replace(/\/?$/, '/');
const settings = { populationSize: 12, generations: 6, mutationRate: .16, crossoverRate: .8, seed: 9 };
const json = async (path, body, status = 200) => {
  const response = await fetch(new URL(path, base), body === undefined ? {} : {
    method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body)
  });
  assert.equal(response.status, status, `${path}: ${await response.clone().text()}`);
  return response.json();
};
const near = (actual, expected, tolerance = 1e-5) => assert.ok(
  Number.isFinite(actual) && Math.abs(actual - expected) <= tolerance,
  `${actual} != ${expected}`
);
let config;
const results = new Map();

test('configuration and both complete web assets are served', async () => {
  config = await json('api/config');
  assert.equal(config.variant, 9);
  const matrix = config.payoffMatrix;
  assert.equal(matrix.length, 5);
  matrix.forEach(row => { assert.equal(row.length, 5); row.forEach(v => assert.ok(v >= -10 && v <= 10)); });
  assert.equal(config.scenarios.length, 5);
  assert.deepEqual(new Set(config.scenarios.map(s => s.turns)), new Set([50, 100]));
  for (const path of ['', 'app.js', 'styles.css']) {
    const response = await fetch(new URL(path, base));
    assert.equal(response.status, 200);
    assert.ok((await response.text()).length > 200, `Missing ${path || 'index.html'}`);
  }
});

function inspectRun(run, expectedAlgorithm, matrix) {
  assert.equal(run.algorithm, expectedAlgorithm);
  assert.equal(run.bestStrategy.length, 5);
  run.bestStrategy.forEach(action => assert.ok(Number.isInteger(action) && action >= 0 && action <= 4));
  assert.equal(run.wins + run.draws + run.losses, 50);
  near(run.winRatePct, run.wins * 2, .011);
  assert.ok(run.elapsedMs >= 0);
  assert.ok(run.evaluations > 0 && run.simulatedTurns > 0);
  assert.ok(run.winningStrategies >= 0 && run.winningStrategies <= run.totalStrategies);
  assert.ok(run.totalStrategies <= settings.populationSize && run.totalStrategies > 0);
  const trainingEvaluations = settings.populationSize * (settings.generations + 1) * (expectedAlgorithm === 'coevolution' ? 2 : 1);
  assert.equal(run.trainingEvaluations, trainingEvaluations);
  assert.equal(run.validationEvaluations, run.totalStrategies);
  assert.equal(run.evaluations, trainingEvaluations + run.totalStrategies);
  assert.equal(run.matchEvaluations, trainingEvaluations * (expectedAlgorithm === 'coevolution' ? 7 : 5) + run.totalStrategies * 50);
  assert.equal(run.simulatedTurns, trainingEvaluations * (expectedAlgorithm === 'coevolution' ? 450 : 350) + run.totalStrategies * 3500);
  assert.equal(run.history.length, settings.generations + 1);
  run.history.forEach((h, i) => {
    assert.equal(h.generation, i);
    assert.ok(Number.isFinite(h.bestFitness));
    assert.ok(h.diversity > 0 && h.diversity <= 100);
  });
  assert.equal(run.scenarioResults.length, 5);
  let wins = 0, draws = 0, losses = 0;
  for (const scenario of run.scenarioResults) {
    const definition = config.scenarios.find(s => s.id === scenario.id);
    assert.ok(definition);
    assert.ok([50, 100].includes(scenario.turns));
    assert.equal(scenario.wins + scenario.draws + scenario.losses, 10);
    near(scenario.winRatePct, scenario.wins * 10, .011);
    wins += scenario.wins; draws += scenario.draws; losses += scenario.losses;
    assert.equal(scenario.meanRewardByTurn.length, scenario.turns);
    near(scenario.meanPayoff, scenario.meanRewardByTurn.reduce((a, b) => a + b, 0) / scenario.turns, 1e-4);
    const rolling = scenario.meanRewardByTurn.map((_, i, arr) => {
      const values = arr.slice(Math.max(0, i - 4), i + 1);
      return values.reduce((a, b) => a + b, 0) / values.length;
    });
    const roughness = rolling.slice(1).reduce((sum, value, i) => sum + Math.abs(value - rolling[i]), 0) / (rolling.length - 1);
    near(scenario.roughness, roughness, 1e-4);
    assert.equal(scenario.sampleMatch.length, scenario.turns);
    let cumulative = 0;
    scenario.sampleMatch.forEach((turn, index) => {
      assert.equal(turn.turn, index + 1);
      for (const action of [turn.state, turn.action, turn.opponentAction]) assert.ok(Number.isInteger(action) && action >= 0 && action <= 4);
      assert.equal(turn.action, run.bestStrategy[turn.state]);
      if (index > 0) assert.equal(turn.state, scenario.sampleMatch[index - 1].opponentAction);
      else assert.equal(turn.state, definition.initialState);
      assert.equal(turn.reward, matrix[turn.action][turn.opponentAction]);
      cumulative += turn.reward;
      near(turn.cumulativeReward, cumulative);
      assert.ok(['aggressive', 'defensive', 'random'].includes(turn.opponentTemplate));
      const segment = definition.segments.filter(s => s.fromTurn <= turn.turn).at(-1);
      assert.equal(turn.opponentTemplate, segment.template);
      if (turn.opponentTemplate !== 'random') {
        const previousAgent = index ? scenario.sampleMatch[index - 1].action : definition.initialState;
        const previousOpponent = index ? scenario.sampleMatch[index - 1].opponentAction : definition.initialState;
        const values = Array.from({ length: 5 }, (_, a) => turn.opponentTemplate === 'aggressive'
          ? -matrix[previousAgent][a]
          : Math.min(...matrix.map(row => -row[a])));
        const best = Math.max(...values);
        const chosen = values[previousOpponent] === best ? previousOpponent : values.indexOf(best);
        assert.equal(turn.opponentAction, chosen);
      }
    });
  }
  assert.deepEqual([wins, draws, losses], [run.wins, run.draws, run.losses]);
}

for (const algorithm of ['coevolution', 'steady-state']) {
  test(`${algorithm}: actual policy, payoff traces, scenarios, roughness, and deterministic seed`, async () => {
    config ||= await json('api/config');
    const first = await json('api/run', { ...settings, algorithm });
    inspectRun(first, algorithm, config.payoffMatrix);
    const repeated = await json('api/run', { ...settings, algorithm });
    const omitTime = ({ elapsedMs, ...rest }) => rest;
    assert.deepEqual(omitTime(repeated), omitTime(first));
    results.set(algorithm, first);
  });
}

test('comparison summaries aggregate independent repetitions accurately', async () => {
  const comparison = await json('api/compare', { ...settings, repeats: 2 });
  assert.equal(comparison.repeats, 2);
  assert.equal(comparison.algorithms.length, 2);
  for (const summary of comparison.algorithms) {
    assert.equal(summary.runs.length, 2);
    summary.runs.forEach(run => inspectRun(run, summary.algorithm, config.payoffMatrix));
    assert.deepEqual(summary.runs.map(r => r.seed), [settings.seed, settings.seed + 1]);
    const mean = field => summary.runs.reduce((sum, run) => sum + run[field], 0) / 2;
    near(summary.meanWinRatePct, mean('winRatePct'), 1e-4);
    near(summary.meanWinningStrategies, mean('winningStrategies'), 1e-4);
    near(summary.meanEvaluations, mean('evaluations'), .01);
    near(summary.meanSimulatedTurns, mean('simulatedTurns'), .01);
    near(summary.meanElapsedMs, mean('elapsedMs'), .01);
    const single = results.get(summary.algorithm);
    assert.deepEqual(summary.runs[0].bestStrategy, single.bestStrategy);
    assert.equal(summary.runs[0].wins, single.wins);
  }
});

test('editable matrix is used by every actual payoff calculation', async () => {
  const matrix = Array.from({ length: 5 }, () => [0, 0, 0, 0, 0]);
  const run = await json('api/run', { ...settings, algorithm: 'steady-state', payoffMatrix: matrix });
  inspectRun(run, 'steady-state', matrix);
  assert.equal(run.winRatePct, 0);
  assert.equal(run.draws, 50);
  assert.equal(run.winningStrategies, 0);
  run.scenarioResults.forEach(s => { assert.equal(s.meanPayoff, 0); assert.equal(s.roughness, 0); });
});

test('invalid configurations fail clearly without starting an unbounded computation', async () => {
  const invalid = [
    { algorithm: 'unrecognized' }, { populationSize: 0 }, { populationSize: 81 },
    { generations: 0 }, { generations: 81 }, { mutationRate: -1 }, { mutationRate: 1.1 },
    { crossoverRate: -1 }, { crossoverRate: 1.1 }, { seed: -1 },
    { payoffMatrix: [[1]] }, { payoffMatrix: Array.from({ length: 5 }, () => [11, 0, 0, 0, 0]) }
  ];
  for (const overrides of invalid) {
    const error = await json('api/run', { ...settings, algorithm: 'coevolution', ...overrides }, 400);
    assert.ok(error.error);
  }
  for (const repeats of [0, 6]) {
    const error = await json('api/compare', { ...settings, repeats }, 400);
    assert.ok(error.error);
  }
});
