"use strict";

// Manufactured symbolic plans ONLY. No geometry, coefficients, recorder,
// kernel or study executes. The cross-language case compares operation
// parameter TEXT between the C# production serializer and the JS recipe; it
// does not establish that any source recipe is physically correct.
const test = require("node:test");
const assert = require("node:assert/strict");
const crypto = require("node:crypto");
const path = require("node:path");
const { execFileSync } = require("node:child_process");
const { MixedRecipe } = require("../a68-mixed-recipe");
const { BLOCK, parameterSchedule, recordBytes } = require("../a68-parameter-schedule");

const limits = () => ({ nodes: 100000, bytes: 10000000, nodeBytes: 65536 });
const node = (op, parameters = {}) => ({ op, parameters });
// Independent restatement of the commitment, written without the module.
function expected(nodes) {
  const all = []; const checkpoints = []; let count = 0, zeros = 0;
  for (const n of nodes) {
    if (n.op === "leaf") continue; if (n.op === "zero") { zeros++; continue; }
    all.push(n.op + "\n" + JSON.stringify(n.parameters) + "\n"); count++;
    if (count % 256 === 0) checkpoints.push(crypto.createHash("sha256").update(all.join(""), "ascii").digest("hex"));
  }
  const text = all.join("");
  return { count, zeros, bytes: Buffer.byteLength(text), blockNodes: 256, checkpoints, sha256: crypto.createHash("sha256").update(text, "ascii").digest("hex") };
}
const many = n => Array.from({ length: n }, (_, i) => i % 5 === 0 ? node("zero") : i % 7 === 0 ? node("leaf", { id: "x" + i }) :
  i % 2 ? node("scale", { real: "-" + i + "/3", imaginary: "0" }) : node("component", { form: i }));

test("schedule commits to ordered recorded operations with cumulative prefix digests and a final digest", () => {
  assert.equal(BLOCK, 256);
  for (const n of [0, 1, 255, 256, 257, 1500]) {
    const nodes = many(n), actual = parameterSchedule({ nodes }, limits());
    assert.deepEqual(JSON.parse(JSON.stringify(actual)), expected(nodes)); assert.ok(Object.isFrozen(actual) && Object.isFrozen(actual.checkpoints));
    assert.equal(actual.checkpoints.length, Math.floor(actual.count / 256));
  }
  assert.equal(parameterSchedule({ nodes: [] }, limits()).sha256, crypto.createHash("sha256").digest("hex"));
});

test("leaves are skipped and zeros are counted but never hashed", () => {
  const base = [node("sum"), node("star")], withExtras = [node("leaf", { id: "a" }), node("zero"), node("sum"), node("zero"), node("star"), node("leaf", { id: "b" })];
  const a = parameterSchedule({ nodes: base }, limits()), b = parameterSchedule({ nodes: withExtras }, limits());
  assert.equal(a.sha256, b.sha256); assert.equal(a.bytes, b.bytes); assert.equal(a.count, 2); assert.equal(b.count, 2); assert.equal(a.zeros, 0); assert.equal(b.zeros, 2);
  assert.throws(() => parameterSchedule({ nodes: [node("zero", { real: "1" })] }, limits()), /parameterless zero/);
});

test("any change of operation, parameter text or order changes the commitment from its block onward", () => {
  const nodes = Array.from({ length: 600 }, (_, i) => node("component", { form: i })), base = parameterSchedule({ nodes }, limits());
  for (const mutate of [n => { n[300] = node("component", { form: 9999 }); }, n => { n[300] = node("contract", { axis: 3 }); }, n => { [n[300], n[301]] = [n[301], n[300]]; }]) {
    const changed = nodes.slice(); mutate(changed); const actual = parameterSchedule({ nodes: changed }, limits());
    assert.equal(actual.checkpoints[0], base.checkpoints[0], "earlier complete block is unaffected");
    assert.notEqual(actual.checkpoints[1], base.checkpoints[1]); assert.notEqual(actual.sha256, base.sha256);
  }
});

test("explicit quotas, closed shapes and ASCII text fail closed", () => {
  const nodes = many(300);
  for (const bad of [null, {}, { nodes: 1, bytes: 1 }, { nodes: 0, bytes: 1, nodeBytes: 1 }, { nodes: 1.5, bytes: 1, nodeBytes: 1 }, { bytes: 1, nodes: 1, nodeBytes: 1 }, { ...limits(), extra: 1 }])
    assert.throws(() => parameterSchedule({ nodes }, bad), /explicit closed positive parameter quotas/);
  assert.throws(() => parameterSchedule({ nodes }, { ...limits(), nodes: 299 }), /plan node ceiling/);
  assert.throws(() => parameterSchedule({ nodes }, { ...limits(), bytes: expected(nodes).bytes - 1 }), /cumulative schedule byte ceiling/);
  assert.throws(() => parameterSchedule({ nodes }, { ...limits(), nodeBytes: 10 }), /per-operation parameter byte ceiling/);
  for (const plan of [null, {}, { nodes: {} }]) assert.throws(() => parameterSchedule(plan, limits()), /independent tensor plan nodes/);
  for (const bad of [node("scale2"), node(""), node(7), node("sum", null), node("sum", []), node("sum", "{}"), node("scale", { real: "\u00e9" })])
    assert.throws(() => parameterSchedule({ nodes: [bad] }, limits()), /A68 parameter schedule/);
  assert.throws(() => parameterSchedule({ nodes: [null] }, limits()), /plan node object/);
  assert.equal(recordBytes("sum", {}, 16).toString("ascii"), "sum\n{}\n");
});

test("C# production parameter serialization and the JS recipe agree byte for byte on every recorded operation kind", () => {
  const stdout = execFileSync("dotnet", ["exec", path.join(__dirname, "a68-template-catalog/bin/Release/net10.0/A68TemplateCatalog.dll"), "--parameter-records"],
    { cwd: path.resolve(__dirname, "../../.."), encoding: "utf8", timeout: 60000, maxBuffer: 1 << 20 });
  const observed = JSON.parse(stdout);
  const matrix = { name: "a", matrix: [{ row: 0, column: 0, value: "1/2" }, { row: 0, column: 7, value: "2" }, { row: 7, column: 0, value: "-3" }] };
  const r = new MixedRecipe({ leaves: [{ id: "x", degree: 1, source: "manufactured-only", sha256: "0".repeat(64) }],
    constants: ["0", "1", "-1", "-1/2", "1/3", "907712"], matrices: [matrix] });
  r.RegisterLeaf("x"); const x = r.Leaf("x"), a = r.Matrix("a");
  r.Unit(3, 16, "-1/2", "0"); r.Times(x, "907712"); r.Times(x, "1/3"); const wedge = r.P(x, x, "W"); r.P(x, x, "A"); r.Transpose(x, wedge, "C"); r.Hodge(x);
  const spin = r.Spin(a); r.HodgeAdjoint(spin, 14); r.Motion(a, x); r.Pullback(a, x); r.Raise(x); r.Contract(x, 13); r.Component(wedge, 16383); r.Sum(x, x);
  const plan = r.Finish(), recorded = plan.nodes.filter(n => n.op !== "leaf" && n.op !== "zero");
  assert.deepEqual(recorded.map(n => n.op), ["unit", "scale", "scale", "product", "product", "transpose", "star", "spin", "starAdjoint", "motion", "pullback", "raise", "contract", "component", "sum"]);
  assert.deepEqual(observed.records, recorded.map(n => [n.op, JSON.stringify(n.parameters)]));
  // The C# digest is assembled by the harness's own helper from C# text.
  assert.deepEqual(JSON.parse(JSON.stringify(parameterSchedule(plan, limits()))), observed.schedule);
});
