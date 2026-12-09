"use strict";
// Exact production host code loaded in a VM with TWO explicit test doubles:
// the private configuration authenticator and the preparation service. Real
// child processes are the adversarial metadata-only fixture, which never
// loads a scientific module. This exercises process ownership, deadlines and
// cleanup ONLY. No source preparation, geometry, coefficient or study runs,
// and the successful path below is a manufactured service result.
const test = require("node:test"), assert = require("node:assert/strict");
const fs = require("node:fs"), path = require("node:path"), vm = require("node:vm");
const { createRequire } = require("node:module");
const file = path.resolve(__dirname, "../a68-source-preparation-host.js"), realRequire = createRequire(file);
const root = path.resolve(__dirname, "../../.."), child = path.join(__dirname, "a68-template-process-child.js");
const snapshotLimits = { nodes: 10000, arraySlots: 10000, stringCharacters: 100000, maxDepth: 16 };
const sha = "a".repeat(64);

function load(state) {
  const module = { exports: {} };
  const doubles = {
    "./a68-template-process-host": { validatedCheckpointConfiguration(result) {
      state.calls.push("authenticate"); if (result !== state.preflightResult) throw new Error("A68 template process: private clean configured process result required");
      return { producerCommitments: { profileSha256: state.profileSha256 }, health: () => ({ failed: state.configurationFailed }) };
    } },
    "./a68-source-preparation-service": { serveSourcePreparation(options) {
      state.calls.push("serve"); state.served = options; return state.service(options);
    } }
  };
  vm.runInNewContext(fs.readFileSync(file, "utf8"), { module, Buffer, setTimeout, clearTimeout, process, Promise, Error, JSON, Object, Reflect, Number, Array, Math,
    require: name => Object.hasOwn(doubles, name) ? doubles[name] : realRequire(name) }, { filename: file });
  return module.exports.runSourcePreparationProcess;
}
function fixture(mode = "stall") {
  const state = { calls: [], preflightResult: Object.freeze({}), profileSha256: sha, configurationFailed: false, served: null, admitted: null,
    // Default manufactured service: never completes, like a silent peer.
    service: () => new Promise(() => {}) };
  const options = { launch: { executable: process.execPath, arguments: [child, mode], workingDirectory: root, environment: {} },
    preflightResult: state.preflightResult, preparationPolicy: { manufactured: true }, preparationLimits: { manufactured: true }, snapshotLimits,
    transportLimits: { frameBytes: 200000, totalInputBytes: 20000000, replyBytes: 20000, totalOutputBytes: 4000000, timeoutMs: 300 },
    processLimits: { timeoutMs: 400, killGraceMs: 200, stdoutBytes: 128, stderrBytes: 128 },
    admitLaunch(value) { state.calls.push("admit"); state.admitted = value; }, admitStage() {} };
  return { state, options, run: load(state) };
}
async function rejection(f, pattern, protocolCompleted = false) {
  let error;
  try { await f.run(f.options); } catch (caught) { error = caught; }
  assert.ok(error, "never accept a failed session"); if (pattern) assert.match(error.message, pattern);
  if (error.evidence) { assert.equal(error.evidence.scientificExecutionAuthorized, false); assert.equal(error.evidence.protocolCompleted, protocolCompleted); }
  return error;
}

test("host requires closed options, callbacks, absolute launch, explicit environment and positive nested quotas before any admission", async () => {
  for (const mutate of [o => { delete o.admitStage; }, o => { o.extra = 1; }, o => { o.admitLaunch = null; }, o => { o.admitStage = "x"; },
    o => { o.launch.executable = "node"; }, o => { o.launch.workingDirectory = "."; }, o => { o.launch.arguments = "x"; }, o => { o.launch.arguments = [1]; },
    o => { o.launch.environment = null; }, o => { o.launch.environment = { "BAD-NAME": "x" }; }, o => { o.launch.shell = true; },
    o => { o.processLimits.timeoutMs = 0; }, o => { o.processLimits.extra = 1; }, o => { o.transportLimits.frameBytes = 1.5; },
    o => { o.transportLimits.timeoutMs = o.processLimits.timeoutMs + 1; }]) {
    const f = fixture(); mutate(f.options); const error = await rejection(f);
    assert.equal(error.evidence, undefined, "rejected before any child existed"); assert.equal(f.state.calls.includes("admit"), false); assert.equal(f.state.calls.includes("serve"), false);
  }
});

test("an unauthenticated or unhealthy configured preflight result never reaches launch admission", async () => {
  const forged = fixture(); forged.options.preflightResult = {};
  await rejection(forged, /private clean configured process result/); assert.deepEqual(forged.state.calls, ["authenticate"]);
  const commitment = fixture(); commitment.state.profileSha256 = "A".repeat(64);
  await rejection(commitment, /authenticated producer profile commitment/); assert.equal(commitment.state.calls.includes("admit"), false);
  const unhealthy = fixture(); unhealthy.options.admitLaunch = () => { unhealthy.state.calls.push("admit"); unhealthy.state.configurationFailed = true; };
  const error = await rejection(unhealthy, /healthy authenticated configuration after launch admission/);
  assert.equal(error.evidence, undefined); assert.equal(unhealthy.state.calls.includes("serve"), false);
});

test("launch admission is synchronous void and receives a frozen snapshot with the authenticated commitment", async () => {
  for (const admit of [() => true, async () => {}, () => { throw new Error("manufactured launch refusal"); }]) {
    const f = fixture(); f.options.admitLaunch = admit; const error = await rejection(f);
    assert.equal(error.evidence, undefined); assert.equal(f.state.calls.includes("serve"), false);
  }
  const f = fixture("exit7"); let seen = null;
  f.options.admitLaunch = value => { seen = value; f.options.launch.arguments.push("mutated-after-admission"); };
  await rejection(f);
  assert.ok(Object.isFrozen(seen) && Object.isFrozen(seen.launch) && Object.isFrozen(seen.launch.arguments));
  assert.deepEqual(JSON.parse(JSON.stringify(seen.launch.arguments)), [child, "exit7"]); assert.equal(seen.producerProfileSha256, sha);
  assert.deepEqual(Object.keys(seen), ["launch", "producerProfileSha256", "processLimits", "transportLimits"]);
});

test("own-data launch snapshots reject getters without invoking them", async () => {
  const f = fixture(); let read = false;
  Object.defineProperty(f.options.launch, "executable", { enumerable: true, get() { read = true; return process.execPath; } });
  await rejection(f); assert.equal(read, false); assert.equal(f.state.calls.includes("admit"), false);
});

test("the service receives the owned pipes, the unmodified authenticated result and the caller's policy objects", async () => {
  const f = fixture("exit0"); await rejection(f);
  const s = f.state.served; assert.equal(s.preflightResult, f.state.preflightResult); assert.equal(s.preparationPolicy, f.options.preparationPolicy);
  assert.equal(s.preparationLimits, f.options.preparationLimits); assert.equal(s.admitStage, f.options.admitStage);
  assert.equal(typeof s.input.on, "function"); assert.equal(typeof s.output.write, "function"); assert.notEqual(s.input, s.output);
  assert.deepEqual(JSON.parse(JSON.stringify(s.limits)), f.options.transportLimits);
  assert.deepEqual(Object.keys(s), ["input", "output", "preflightResult", "preparationPolicy", "preparationLimits", "snapshotLimits", "limits", "admitStage"]);
});

test("a child that exits, stalls or ignores SIGTERM without the complete protocol is reaped and never accepted", async () => {
  for (const mode of ["exit0", "exit7", "stall"]) {
    const f = fixture(mode); f.state.service = o => new Promise((_, reject) => { o.input.once("close", () => reject(new Error("manufactured service: peer closed"))); });
    const error = await rejection(f); assert.ok(error.evidence.childPid > 0);
    assert.equal(error.evidence.closed, true); assert.equal(error.evidence.cleanupConfirmed, true);
  }
  const stubborn = fixture("ignore-term"); const error = await rejection(stubborn, /deadline/);
  assert.equal(error.evidence.signal, "SIGKILL"); assert.equal(error.evidence.cleanupConfirmed, true);
});

test("service failure, diagnostic quotas and spawn failure carry bounded evidence and clean up", async () => {
  const failing = fixture("stall"); failing.state.service = async () => { throw new Error("manufactured service refusal"); };
  const refused = await rejection(failing, /manufactured service refusal/); assert.equal(refused.evidence.cleanupConfirmed, true);
  for (const mode of ["stdout", "stderr"]) {
    const f = fixture(mode), error = await rejection(f, new RegExp(mode + " quota"));
    assert.equal(error.evidence[mode + "Bytes"], 0); assert.equal(error.evidence[mode + "Base64"], ""); assert.equal(error.evidence.cleanupConfirmed, true);
  }
  const diagnostic = fixture("diagnostic"), kept = await rejection(diagnostic, /deadline/);
  assert.equal(Buffer.from(kept.evidence.stderrBase64, "base64").toString(), "manufactured rejection\n");
  const absent = fixture(); absent.options.launch.executable = "/tmp/a68-deliberately-absent-executable";
  const error = await rejection(absent, /spawn failure ENOENT/); assert.equal(error.evidence.spawnError, "ENOENT"); assert.equal(error.evidence.childPid, null);
});

test("a manufactured complete service result still requires a clean silent zero exit and claims no authority", async () => {
  const manufactured = Object.freeze({ requests: 2832, manufactured: true });
  const noisy = fixture("diagnostic"); noisy.state.service = async () => manufactured; noisy.options.processLimits.timeoutMs = 400;
  await rejection(noisy, undefined, true); // stderr output and a stalled child: completion of the protocol alone is not acceptance
  const nonzero = fixture("exit7"); nonzero.state.service = async () => manufactured;
  const bad = await rejection(nonzero, /clean zero child exit/, true); assert.equal(bad.evidence.exitCode, 7);
  const clean = fixture("exit0"); clean.state.service = async () => manufactured;
  const result = await clean.run(clean.options);
  assert.equal(result.preparation, manufactured); assert.equal(result.producerProfileSha256, sha);
  assert.deepEqual(JSON.parse(JSON.stringify(result.process)), { exitCode: 0, signal: null, stdoutBytes: 0, stderrBytes: 0, ownedProcessGroupGone: true });
  assert.deepEqual(JSON.parse(JSON.stringify(result.scope)), { completeProtocolAndProcessExitChecked: true, executableClosurePinnedHere: false,
    producerProcessIdentityEstablished: false, upstreamCertificateProofEstablished: false, resourceSufficiencyProved: false, totalProcessMemoryProved: false,
    hardCpuDeadlineProved: false, allDescendantsContained: false, scientificExecutionAuthorized: false });
  assert.ok(Object.isFrozen(result) && Object.isFrozen(result.scope));
  const late = fixture("exit0"); late.state.service = async () => { late.state.configurationFailed = true; return manufactured; };
  await rejection(late, /healthy authenticated configuration at completion/, true);
});

test("the genuine authenticator refuses a plain look-alike before any launch (no doubles)", async () => {
  const { runSourcePreparationProcess } = require("../a68-source-preparation-host");
  const f = fixture(); let admitted = false; f.options.admitLaunch = () => { admitted = true; };
  await assert.rejects(() => runSourcePreparationProcess(f.options), /private clean configured process result required/); assert.equal(admitted, false);
});
