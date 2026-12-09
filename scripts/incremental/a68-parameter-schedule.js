"use strict";

// Independent live parameter schedule for ONE prepared context. Input is the
// source-derived symbolic tensor plan, never an observed producer graph.
// Output is a bounded commitment: the recorded-operation count, a ceiling on
// parameterless zero operations, and cumulative SHA-256 prefix digests every
// BLOCK recorded operations plus the final digest.
//
// LIMITS. This is block-granular, not per-operation: a wrong parameter is
// rejected by the consumer at the end of its block (at most BLOCK - 1 further
// operations later), or at the checkpoint for a trailing partial block. It
// commits to operation names and canonical parameter text ONLY. It does not
// bind operands, degrees, results or coefficients; the complete late graph
// replay remains mandatory. Not a certificate and no scientific authorization.
const crypto = require("node:crypto");

const BLOCK = 256;
const need = (ok, why) => { if (!ok) throw new Error("A68 parameter schedule: " + why); };
const integer = n => Number.isSafeInteger(n) && n > 0;

// One schedule record: ASCII operation, LF, canonical parameter JSON, LF.
function recordBytes(op, parameters, nodeBytes) {
  need(typeof op === "string" && /^[A-Za-z]{1,32}$/.test(op), "closed ASCII operation name");
  need(parameters !== null && typeof parameters === "object" && !Array.isArray(parameters), "object operation parameters");
  const text = JSON.stringify(parameters);
  need(typeof text === "string" && text.length <= nodeBytes - op.length - 2, "per-operation parameter byte ceiling");
  need(/^[\x20-\x7e]*$/.test(text), "printable ASCII canonical parameters");
  return Buffer.from(op + "\n" + text + "\n", "ascii");
}

function parameterSchedule(tensorPlan, limits) {
  need(limits !== null && typeof limits === "object" && JSON.stringify(Reflect.ownKeys(limits)) === JSON.stringify(["nodes", "bytes", "nodeBytes"]) &&
    [limits.nodes, limits.bytes, limits.nodeBytes].every(integer), "explicit closed positive parameter quotas");
  need(tensorPlan !== null && typeof tensorPlan === "object" && Array.isArray(tensorPlan.nodes), "independent tensor plan nodes");
  need(tensorPlan.nodes.length <= limits.nodes, "prospective plan node ceiling");
  const running = crypto.createHash("sha256"), checkpoints = [];
  let count = 0, zeros = 0, bytes = 0;
  for (const node of tensorPlan.nodes) {
    need(node !== null && typeof node === "object", "plan node object");
    if (node.op === "leaf") continue;
    if (node.op === "zero") {
      // Explicit and lazily materialized zeros are indistinguishable in the
      // plan and carry no parameter content. Bound their number, hash none.
      need(JSON.stringify(node.parameters) === "{}", "parameterless zero operation"); zeros++; continue;
    }
    const record = recordBytes(node.op, node.parameters, limits.nodeBytes);
    need(record.length <= limits.bytes - bytes, "cumulative schedule byte ceiling"); bytes += record.length;
    running.update(record); count++;
    if (count % BLOCK === 0) checkpoints.push(running.copy().digest("hex"));
  }
  return Object.freeze({ count, zeros, bytes, blockNodes: BLOCK, checkpoints: Object.freeze(checkpoints), sha256: running.digest("hex") });
}

module.exports = { BLOCK, parameterSchedule, recordBytes };
