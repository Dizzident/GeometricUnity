"""x678 s1: the operator span as two-sided Clifford multiplications (exact, Q(i)).
usage: python3 s1_span.py p q      (signature: p plus, q minus axes)"""
import sys, itertools
from cla import *

p_, q_ = int(sys.argv[1]), int(sys.argv[2])
n = p_ + q_
alg = Alg([1] * p_ + [-1] * q_)
eta = alg.eta
Om = alg.Om()
Id = {0: ONE}
print("signature", (p_, q_), "Om^2 =", alg.mul(Om, Om))
g = [alg.mono([a]) for a in range(n)]
gu = [alg.up(a) for a in range(n)]
Pset = {"1": Id, "Om": Om}
Qraw = {"G2": Id, "iOmG2": vscale(Om, I1)}
Qel = {"1": Id, "Om": Om}
mul = alg.mul

# ---------- term lists:  list of (j,a,b,U,W,coef)
def to_vec(terms):
    out = {}
    for (j, a, b, U, W, c) in terms:
        op_term(alg, j, a, b, U, W, c, out)
    return out

def brC(Y, terms):   # C(Y, T) = Y T - T Y
    return [(j, a, b, mul(Y, U), W, c) for (j, a, b, U, W, c) in terms] + \
           [(j, a, b, U, mul(W, Y), -c) for (j, a, b, U, W, c) in terms]

def brA(Y, terms):   # A(Y, T) = i (Y T + T Y)
    return [(j, a, b, mul(Y, U), W, c * I1) for (j, a, b, U, W, c) in terms] + \
           [(j, a, b, U, mul(W, Y), c * I1) for (j, a, b, U, W, c) in terms]
BR = {"C": brC, "A": brA}

elem = {}
for pn, P in Pset.items():
    # contraction type  P g^a F_aj , F_aj P g^a
    elem["c_left[%s]" % pn] = to_vec([(j, a, j, mul(P, gu[a]), Id, ONE) for j in range(n) for a in range(n)])
    elem["c_right[%s]" % pn] = to_vec([(j, a, j, Id, mul(P, gu[a]), ONE) for j in range(n) for a in range(n)])
    elem["LL[%s]" % pn] = to_vec([(j, a, b, mul(P, mul(g[j], mul(gu[a], gu[b]))), Id, ONE)
                                  for j in range(n) for a in range(n) for b in range(a + 1, n)])
    elem["RR[%s]" % pn] = to_vec([(j, a, b, Id, mul(mul(gu[a], gu[b]), mul(g[j], P)), ONE)
                                  for j in range(n) for a in range(n) for b in range(a + 1, n)])
    for qn, Q in Qel.items():
        elem["LR[%s;%s]" % (pn, qn)] = to_vec([(j, a, b, mul(P, g[j]), mul(Q, mul(gu[a], gu[b])), ONE)
                                               for j in range(n) for a in range(n) for b in range(a + 1, n)])
        elem["RL[%s;%s]" % (pn, qn)] = to_vec([(j, a, b, mul(Q, mul(gu[a], gu[b])), mul(P, g[j]), ONE)
                                               for j in range(n) for a in range(n) for b in range(a + 1, n)])
enames = list(elem.keys()); evecs = [elem[k] for k in enames]
print("elementary two-sided operators:", len(enames))
rk, rel = reduce_set(evecs)
print("rank of elementary set:", rk)

raw = {}
for pn, P in Pset.items():
    for xn, X in BR.items():
        t = []
        for j in range(n):
            base = [(j, a, j, Id, Id, ONE) for a in range(n) if a != j]
            # X(P g^a, F_aj): bracket applied term by term with the a-dependent left factor
            for (jj, a, b, U, W, c) in base:
                t += X(mul(P, gu[a]), [(jj, a, b, U, W, c)])
        raw["first[%sG,%s]" % (pn, xn)] = to_vec(t)
        for qn, Q in Qraw.items():
            for x3n, X3 in BR.items():
                t = []
                for j in range(n):
                    inner = []
                    for a in range(n):
                        for b in range(a + 1, n):
                            inner += X3(mul(Q, mul(gu[a], gu[b])), [(j, a, b, Id, Id, ONE)])
                    t += X(mul(P, g[j]), inner)
                raw["second[%sG,%s;%s,%s]" % (pn, xn, qn, x3n)] = to_vec(t)
rnames = list(raw.keys()); rvecs = [raw[k] for k in rnames]
print("raw operators:", len(rnames))
rk_raw, rel_raw = reduce_set(rvecs)
print("P1: complex rank of the 20 raw operators:", rk_raw, "  number of linear identities:", len(rel_raw))
for r in rel_raw:
    print("   identity:", " + ".join("(%r) %s" % (c, rnames[k]) for k, c in sorted(r.items())))
rk_both, _ = reduce_set(evecs + rvecs)
print("P1: rank of elementary + raw together:", rk_both, "(equal spans iff = both ranks)")

# ---------- real structure: conj(c U (x) W) = conj(c) W^dd (x) U^dd, e_I^dd = (-1)^{|I|} reverse(e_I)
def ddag(I):
    k = bin(I).count("1")
    return (-1) ** k * (-1) ** (k * (k - 1) // 2)

def conj(v):
    out = {}
    for (j, a, b, I, J), c in v.items():
        out[(j, a, b, J, I)] = c.conj() * ddag(I) * ddag(J)
    return out

def same(u, v):
    w = dict(u); vadd(w, v, -1); return not w
print("all 20 raw operators real (preserve the u-type real form):", all(same(conj(v), v) for v in rvecs))

# ---------- gauge-perpendicular family
def triple(j, a, b):
    return mul(g[j], mul(gu[a], gu[b]))
def mk(side, P):
    t = []
    for j in range(n):
        for a in range(n):
            for b in range(a + 1, n):
                if j in (a, b): continue
                if side == "L": t.append((j, a, b, mul(P, triple(j, a, b)), Id, ONE))
                else: t.append((j, a, b, Id, mul(P, triple(j, a, b)), ONE))
    return to_vec(t)
L = mk("L", Id); R = mk("R", Id); Lp = mk("L", Om); Rp = mk("R", Om)
def comb(*pairs):
    out = {}
    for c, v in pairs: vadd(out, v, c)
    return out
E3A = comb((-1, L), (-1, R)); E3C = comb((I1, L), (-I1, R))
OE3A = comb((-1, Lp), (-1, Rp)); OE3C = comb((I1, Lp), (-I1, Rp))
named = {"L": L, "R": R, "L'": Lp, "R'": Rp, "E3A": E3A, "E3C": E3C, "OmE3A": OE3A, "OmE3C": OE3C}
for k, v in named.items():
    r2, _ = reduce_set(evecs + [v])
    print("  %-6s in span: %s   real: %s   left-only: %s" % (k, r2 == rk, same(conj(v), v),
          all(key[4] == 0 for key in v)))
print("rank{L,R,L',R'} =", reduce_set([L, R, Lp, Rp])[0])

# express E3A, E3C in raw operators
def express(v, basis, names):
    r, rels = reduce_set(basis + [v])
    for t in rels:
        if len(basis) in t:
            c0 = t[len(basis)]
            return {names[k]: -(c / c0) for k, c in t.items() if k != len(basis)}
    return None
ind = []  # independent subset of raw
acc = []
for k, v in enumerate(rvecs):
    if reduce_set(acc + [v])[0] > len(acc): acc.append(v); ind.append(k)
inames = [rnames[k] for k in ind]
for nm in ("E3A", "E3C", "OmE3A", "OmE3C"):
    print("  %s =" % nm, express(named[nm], acc, inames))

# gauge perpendicularity functional: eta^{jj} T_j^{ab} + eta^{aa} T_a^{jb} (antisymmetric extension in ab)
def gperp(v):
    full = {}
    for (j, a, b, I, J), c in v.items():
        full[(j, a, b, I, J)] = c
        full[(j, b, a, I, J)] = -c
    out = {}
    for (j, a, b, I, J), c in full.items():
        for key in ((j, a), (a, j)):
            jj, aa = key
            # contribution of T_j^{ab} to S[(jj,aa),b]: appears in S[(j,a)] and S[(a,j)]
            k = (min(j, a), max(j, a), b, I, J)
        k = (min(j, a), max(j, a), b, I, J)
        val = c * eta[j] * (2 if j == a else 1)
        cur = out.get(k)
        cur = val if cur is None else cur + val
        if cur.iszero(): out.pop(k, None)
        else: out[k] = cur
    return out
gimg = [gperp(v) for v in evecs]
rkg, relg = reduce_set(gimg)
print("P2: gauge-perp constraint rank on the 16 elementary:", rkg, " solution dimension:", len(relg))
sol = [comb(*[(c, evecs[k]) for k, c in r.items()]) for r in relg]
print("    solution space == span{L,R,L',R'}:", reduce_set(sol + [L, R, Lp, Rp])[0] == len(sol) == 4)
print("    gperp(L),(R),(L'),(R') zero:", [not gperp(v) for v in (L, R, Lp, Rp)])
print("    gperp of each raw two-term building block zero:", sum(1 for v in rvecs if not gperp(v)), "of 20")

# left-only subspace of the complexified span
rkl, rell = reduce_set(evecs, keyfilter=lambda k: k[4] != 0)
print("P3: left-only subspace of the complex 16-span: dimension", len(rell))
for r in rell:
    print("     ", {enames[k]: c for k, c in r.items()})
lsol = [comb(*[(c, evecs[k]) for k, c in r.items()]) for r in rell]
print("    left-only and gauge-perp: dimension", len(lsol) + 4 - reduce_set(lsol + [L, R, Lp, Rp])[0],
      "; contains L:", reduce_set(lsol + [L])[0] == len(lsol), " L':", reduce_set(lsol + [Lp])[0] == len(lsol))
rkr, relr = reduce_set(evecs, keyfilter=lambda k: k[3] != 0)
print("    right-only subspace: dimension", len(relr))
# real span intersect left-only: real combos x_k raw_k (x real) with J != 0 components zero.
# real-linear system: split each coefficient into (re, im) keys.
def realify(v, flt):
    out = {}
    for k, c in v.items():
        if not flt(k): continue
        if c.re != 0: out[k + (0,)] = GQ(c.re)
        if c.im != 0: out[k + (1,)] = GQ(c.im)
    return out
rr_all, rel_all = reduce_set([realify(v, lambda k: True) for v in rvecs])
rr_left, rel_left = reduce_set([realify(v, lambda k: k[4] != 0) for v in rvecs])
print("    REAL rank of the 20 raw:", rr_all, "; real rank after deleting the left-only components:", rr_left,
      " => real span intersect left-only has dimension", rr_all - rr_left)
# real members of the gauge-perp family: real combos of E3A,E3C,OmE3A,OmE3C
print("    E3A,E3C,OmE3A,OmE3C real:", [same(conj(v), v) for v in (E3A, E3C, OE3A, OE3C)])
print("    conj(L) == -R ? ", same(conj(L), vscale(R, -1)), "  conj(L) == R ?", same(conj(L), R),
      "  conj(L') == R' ?", same(conj(Lp), Rp), " conj(L') == -R' ?", same(conj(Lp), vscale(Rp, -1)))
print("done")

# ---- identity-leg family: obstruction operators  (P1 c_left + P2 LL)(F) psi + s F ^ (Q g_jab) psi  =  left-only(4) + span{R,R'}
Wm = lsol + [R, Rp]
print("identity-leg obstruction family W = left-only + span{R,R'}: complex dimension", reduce_set(Wm)[0])
allr = lambda k: True
vecsR = [realify(v, allr) for v in rvecs] + [realify(v, allr) for v in Wm] + [realify(vscale(v, I1), allr) for v in Wm]
rkW, relW = reduce_set(vecsR)
print("   real span intersect W: real dimension", len(relW) - (len(rvecs) - rr_all))
inter = []
for r in relW:
    v = comb(*[(c, rvecs[k]) for k, c in r.items() if k < len(rvecs)])
    if v: inter.append(v)
print("   that intersection lies in span_C{E3A,E3C,OmE3A,OmE3C}:", reduce_set([E3A, E3C, OE3A, OE3C] + inter)[0] == 4,
      "; number of nonzero intersection generators:", len(inter))
print("done2")
