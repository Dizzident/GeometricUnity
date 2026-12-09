"use strict";

// POSIX process ownership for the SOURCE-PREPARATION protocol: one owned
// producer process group, its fd3/fd4 pipes bound to the genuine independent
// preparation service, bounded diagnostics, one whole-process deadline and
// confirmed cleanup. It mirrors the metadata preflight host; it shares none
// of its state.
//
// NOT a scientific launcher. No default command, environment, policy or
// quota. The reviewed caller must independently admit and pin the complete
// executable/source closure in admitLaunch; this host does not establish that
// closure, any resource sufficiency, a hard CPU or memory bound, containment
// of descendants that leave the process group, or FIRST authorization. A
// clean result means the protocol and the owned process finished, nothing
// more. Synchronous source work inside the service cannot be interrupted by
// the event-loop deadline; that needs separately reviewed external control.
const path = require("node:path");
const { spawn } = require("node:child_process");
const { performance } = require("node:perf_hooks");
const { snapshotCanonicalMetadata } = require("./a68-canonical-metadata");
const { validatedCheckpointConfiguration } = require("./a68-template-process-host");
const { serveSourcePreparation } = require("./a68-source-preparation-service");

const need = (ok, why) => { if (!ok) throw new Error("A68 source preparation process: " + why); };
const same = (a, b) => JSON.stringify(a) === JSON.stringify(b);
const positive = n => Number.isSafeInteger(n) && n > 0;
function fields(value, names) {
  need(value && typeof value === "object" && !Array.isArray(value) && same(Reflect.ownKeys(value), names), "closed ordered fields " + names.join(","));
  return Object.fromEntries(names.map(name => {
    const d = Object.getOwnPropertyDescriptor(value, name); need(d && Object.hasOwn(d, "value"), "own data field " + name); return [name, d.value];
  }));
}
function freeze(value) { if (value && typeof value === "object" && !Object.isFrozen(value)) { Object.values(value).forEach(freeze); Object.freeze(value); } return value; }

async function runSourcePreparationProcess(options) {
  const started = performance.now();
  options = fields(options, ["launch", "preflightResult", "preparationPolicy", "preparationLimits", "snapshotLimits", "transportLimits", "processLimits", "admitLaunch", "admitStage"]);
  need(process.platform !== "win32", "POSIX dedicated process-group host required");
  const { admitLaunch, admitStage, preflightResult } = options;
  need(typeof admitLaunch === "function" && typeof admitStage === "function", "mandatory independent launch and stage admission");
  // The authenticated configured metadata preflight is a precondition of ANY
  // launch. A plain look-alike object cannot mint it.
  const admitted = validatedCheckpointConfiguration(preflightResult);
  const producerProfileSha256 = admitted.producerCommitments?.profileSha256;
  need(typeof producerProfileSha256 === "string" && /^[a-f0-9]{64}$/.test(producerProfileSha256), "authenticated producer profile commitment");
  // Launch, process and transport declarations are snapshotted here. Policy
  // and preparation limits are snapshotted by the service that owns them.
  const captured = snapshotCanonicalMetadata({ launch: options.launch, transportLimits: options.transportLimits, processLimits: options.processLimits }, options.snapshotLimits).value;
  const launch = fields(captured.launch, ["executable", "arguments", "workingDirectory", "environment"]);
  need(typeof launch.executable === "string" && path.isAbsolute(launch.executable) && typeof launch.workingDirectory === "string" && path.isAbsolute(launch.workingDirectory), "explicit absolute executable and working directory");
  need(Array.isArray(launch.arguments) && launch.arguments.every(arg => typeof arg === "string"), "explicit argument array without a shell");
  need(launch.environment && typeof launch.environment === "object" && !Array.isArray(launch.environment) &&
    Object.entries(launch.environment).every(([key, value]) => /^[A-Za-z_][A-Za-z0-9_]*$/.test(key) && typeof value === "string"), "explicit own environment; never inherit credentials");
  const cap = fields(captured.processLimits, ["timeoutMs", "killGraceMs", "stdoutBytes", "stderrBytes"]);
  need(Object.values(cap).every(positive) && cap.timeoutMs <= 2147483647 && cap.killGraceMs <= 2147483647, "positive bounded process quotas and timers");
  const transport = fields(captured.transportLimits, ["frameBytes", "totalInputBytes", "replyBytes", "totalOutputBytes", "timeoutMs"]);
  need(Object.values(transport).every(positive) && transport.timeoutMs <= cap.timeoutMs, "transport deadline within whole-process deadline");
  need(admitLaunch(freeze({ launch, producerProfileSha256, processLimits: cap, transportLimits: transport })) === undefined, "synchronous void launch admission required");
  need(admitted.health()?.failed === false, "healthy authenticated configuration after launch admission");
  need(performance.now() - started < cap.timeoutMs, "deadline before process launch");

  let child = null, failure = null, spawnError = null, code = null, signal = null, closed = false, protocolCompleted = false;
  let stdoutBytes = 0, stderrBytes = 0;
  const stdout = [], stderr = [];
  let failSignal;
  const failed = new Promise(resolve => { failSignal = resolve; });
  const fail = error => { if (!failure) { failure = error; failSignal(); } };
  const alive = () => {
    if (!child?.pid) return false;
    try { process.kill(-child.pid, 0); return true; }
    catch (error) { if (error.code === "ESRCH") return false; throw error; }
  };
  const kill = sig => {
    if (!child?.pid) return;
    try { process.kill(-child.pid, sig); }
    catch (error) { if (error.code !== "ESRCH") fail(error); }
  };
  const destroyStreams = () => { if (child) for (const stream of child.stdio) stream?.destroy(); };
  const timer = setTimeout(() => fail(new Error("A68 source preparation process: whole-process deadline")), Math.max(1, cap.timeoutMs - (performance.now() - started)));
  let closePromise;
  async function boundedClose() {
    if (closed || !closePromise) return;
    let timeout;
    try { await Promise.race([closePromise, new Promise(resolve => { timeout = setTimeout(resolve, cap.killGraceMs); })]); }
    finally { clearTimeout(timeout); }
  }
  try {
    child = spawn(launch.executable, [...launch.arguments], { cwd: launch.workingDirectory, env: { ...launch.environment },
      shell: false, detached: true, stdio: ["ignore", "pipe", "pipe", "pipe", "pipe"] });
    closePromise = new Promise(resolve => {
      child.once("close", (exitCode, exitSignal) => { code = exitCode; signal = exitSignal; closed = true; resolve(); });
    });
    child.once("error", error => { spawnError = error.code ?? "unknown"; fail(new Error("A68 source preparation process: spawn failure " + spawnError)); });
    for (const stream of child.stdio) stream?.on("error", fail);
    function collect(chunks, bytes, ceiling, label) {
      need(Buffer.isBuffer(bytes), "binary diagnostic stream");
      const used = label === "stdout" ? stdoutBytes : stderrBytes;
      if (bytes.length > ceiling - used) { fail(new Error("A68 source preparation process: " + label + " quota")); return; }
      if (label === "stdout") stdoutBytes += bytes.length; else stderrBytes += bytes.length;
      chunks.push(Buffer.from(bytes));
    }
    child.stdout.on("data", bytes => collect(stdout, bytes, cap.stdoutBytes, "stdout"));
    child.stderr.on("data", bytes => collect(stderr, bytes, cap.stderrBytes, "stderr"));
    // The service owns the genuine driver; nothing here can substitute one.
    const servicePromise = serveSourcePreparation({ input: child.stdio[3], output: child.stdio[4], preflightResult,
      preparationPolicy: options.preparationPolicy, preparationLimits: options.preparationLimits, snapshotLimits: options.snapshotLimits,
      limits: transport, admitStage }).then(result => { protocolCompleted = true; return { result }; }, error => { fail(error); return { error }; });
    const outcome = await Promise.race([servicePromise, failed.then(() => null)]);
    if (failure) throw failure;
    need(outcome?.result, "complete source preparation protocol result");
    await Promise.race([closePromise, failed]);
    if (failure) throw failure;
    need(closed && code === 0 && signal === null && spawnError === null, "clean zero child exit after complete protocol");
    need(stdoutBytes === 0 && stderrBytes === 0, "no undeclared stdout or stderr on successful preparation");
    need(!alive(), "no surviving owned process group after child exit");
    need(admitted.health()?.failed === false, "healthy authenticated configuration at completion");
    return freeze({ producerProfileSha256, preparation: outcome.result,
      process: { exitCode: code, signal, stdoutBytes, stderrBytes, ownedProcessGroupGone: true },
      scope: { completeProtocolAndProcessExitChecked: true, executableClosurePinnedHere: false, producerProcessIdentityEstablished: false,
        upstreamCertificateProofEstablished: false, resourceSufficiencyProved: false, totalProcessMemoryProved: false,
        hardCpuDeadlineProved: false, allDescendantsContained: false, scientificExecutionAuthorized: false } });
  } catch (error) {
    fail(error); destroyStreams(); kill("SIGTERM"); await boundedClose();
    // The group was created by THIS spawn, never selected from caller input.
    // Escalate even if the group leader exited but descendants kept pipes open.
    if (alive()) kill("SIGKILL"); await boundedClose();
    const evidence = freeze({ childPid: child?.pid ?? null, spawnError, closed, exitCode: code, signal,
      stdoutBytes, stderrBytes, stdoutBase64: Buffer.concat(stdout).toString("base64"), stderrBase64: Buffer.concat(stderr).toString("base64"),
      cleanupConfirmed: closed && !alive(), protocolCompleted, scientificExecutionAuthorized: false });
    const rejected = new Error(failure.message, { cause: failure }); rejected.evidence = evidence; throw rejected;
  } finally {
    clearTimeout(timer); destroyStreams();
  }
}

module.exports = { runSourcePreparationProcess };
