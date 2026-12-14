#!/usr/bin/env python3
"""x680 a1: the true gradient on the 216 invariants, exact; checks (i-a), (i-b), validation of N against the dictionary
reference, Delta = G - Upsilon, grade involution, stable subspaces.   usage: a1_grad.py r_num r_den"""
import sys, time, pickle, random
from fractions import Fraction as Fr
import numpy as np
import g680
from g680 import matmul, transpose
import core, tables
from core import Cl
r = Fr(int(sys.argv[1]), int(sys.argv[2])); tg = g680.rtag(r)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
P("start"); P('=== x680 a1  member O_r = (1 + r Om^) E3A, r =', r, ' lambda 1/2')
mb = g680.load_member(r, P); n = mb['n']; Pm = mb['P']; Pinv = mb['Pinv']; D = mb['D']; AI = mb['AI']; deg = mb['deg']
U, G, Gr = g680.systems(mb)
# ---- (i-b)
PD = matmul(Pm, D); PA = matmul(Pm, AI)
anti = all(PA[i][j] == -PA[j][i] for i in range(n) for j in range(n))
al = None
for i in range(n):
    for j in range(n):
        if PA[i][j] != 0: al = (PD[i][j] - PD[j][i]) / PA[i][j]; break
    if al is not None: break
okal = all(PD[i][j] - PD[j][i] == al * PA[i][j] for i in range(n) for j in range(n))
symD = all(PD[i][j] == PD[j][i] for i in range(n) for j in range(n))
P('(i-b) P A_I antisymmetric: %s ; P D symmetric: %s ; P D - (P D)^t = al P A_I with al = %s exactly on all entries: %s' % (anti, symD, al, okal))
Gg = core.Geom(Fr(1, 2)); cl = Cl(Gg)
tau = sum(Gg.C[13, b, b] for b in range(14))
P('   tr ad_m(e_I) (scaled I axis) = %s ; tr covector of x673 = 4 sc_I theta^I = %s theta^I ; tr ad_m(e_a) for all a: %s' % (tau, 4 * Gg.sc[13], [str(sum(Gg.C[a, b, b] for b in range(14))) for a in range(14)]))
P('   => formal adjoint (O d_B)* = O d_B on invariant fields (symbol anti-self-adjoint + divergence of the invariant current = -tr ad); the EL gradient has linear part D; the reduced functional has (D + D^dag)/2 = D - (al/2) A_I: equal: %s' % (
    all(Gr.M[i][j] == D[i][j] - al / 2 * AI[i][j] for i in range(n) for j in range(n))))
# ---- (i-a) symmetry of P dN at random rational points, non-symmetry of P dQ
random.seed(680)
def dquad(S, T):
    J = [[Fr(0)] * n for _ in range(n)]
    for k in range(n):
        for (a, b), co in S.Q[k].items():
            if T[b] != 0: J[k][a] += co * T[b]
            if T[a] != 0: J[k][b] += co * T[a]
    return J
oka = True; nsQ = 0
for trial in range(3):
    T = [Fr(random.randint(-9, 9), random.randint(1, 5)) for _ in range(n)]
    PJ = matmul(Pm, dquad(G, T))
    oka &= all(PJ[i][j] == PJ[j][i] for i in range(n) for j in range(n))
    PJ = matmul(Pm, dquad(U, T))
    nsQ += sum(1 for i in range(n) for j in range(i) if PJ[i][j] != PJ[j][i])
P('(i-a) P dN(T) symmetric at 3 random rational T (all 216 coordinates non-zero): %s ; P dQ(T) (printed equation) asymmetric entry pairs (sum over the 3 points): %d' % (oka, nsQ))
# ---- validation of N against the dictionary reference: dc3_T(S) = (c3(T+S) - c3(T-S))/2 - c3(S)
d0 = pickle.load(open(g680.X672 + 'inv_1_2.pkl', 'rb')); vecs = d0['vecs']; meta = d0['meta']
forms = None
def form(i): return core.to_oneform(Gg, vecs[i])
Om = cl.volume()
def Oref(w):
    Y = cl.E3(w)
    if r != 0:
        Y2 = cl.E3(w, -1, -1, Om); Y = core.of_add(Y, core.of_scale(Y2, r / 48))
    return Y
def c3ref(T): return cl.pair(T, Oref(cl.wedge(T)))
okN = True; okmid = True
for trial in range(4):
    ids = random.sample(range(n), 3); cs = [Fr(random.randint(-3, 3) or 1, random.randint(1, 2)) for _ in ids]
    ids2 = random.sample(range(n), 2); cs2 = [Fr(random.randint(-2, 2) or 1) for _ in ids2]
    if trial == 0: ids2 = [ids[0], ids2[1]]
    T = tables.from_coords(Gg, [form(i) for i in ids], cs); S = tables.from_coords(Gg, [form(i) for i in ids2], cs2)
    lhs = (c3ref(core.of_add(T, S)) - c3ref(core.of_add(T, S, -1))) / 2 - c3ref(S)
    Tc = [Fr(0)] * n; Sc = [Fr(0)] * n
    for i, ci in zip(ids, cs): Tc[i] += ci
    for i, ci in zip(ids2, cs2): Sc[i] += ci
    NT = [3 * x for x in G.Qx(Tc, Tc)]
    rhs = sum(Sc[i] * Pm[i][j] * NT[j] for i in range(n) if Sc[i] != 0 for j in range(n) if Pm[i][j] != 0)
    okN &= (lhs == rhs)
    if r == 0:
        # mid_j = - sum_{a != b, a,b != j} g^a g^b T_a G_j G_a G_b T_b
        mid = []
        for j in range(14):
            acc = {}
            for a in range(14):
                if a == j or not T[a]: continue
                for b in range(14):
                    if b == j or b == a or not T[b]: continue
                    X = cl.mul(cl.mul(T[a], cl.gam(j, a, b)), T[b])
                    acc = Cl.add(acc, X, Fr(-1, Gg.g[a] * Gg.g[b]))
            mid.append(acc)
        QT = U.Qx(Tc, Tc)
        cm = tables.coords(Gg, meta, mid)
        inspan = tables.from_coords(Gg, [form(i) for i in range(n) if cm[i] != 0], [x for x in cm if x != 0]) == mid
        okmid &= inspan and all(NT[k] == 2 * QT[k] + 2 * cm[k] for k in range(n))
P('validation: P(S, N(T)) == directional derivative of the reference cubic <T,O(T^T)> (dictionary Clifford code) at 4 random (T,S): %s' % okN)
if r == 0: P('   N(T) == 2 Q(T,T) + 2 mid(T), mid_j = -sum_{a!=b} g^a g^b T_a G_jab T_b (phase669), at the same 4 T (mid invariant: in span): %s' % okmid)
# ---- Delta = G - Upsilon : purely quadratic
Dl = []
for k in range(n):
    d = {ab: v for ab, v in G.Q[k].items()}
    for ab, v in U.Q[k].items(): d[ab] = d.get(ab, 0) - v
    Dl.append({ab: v for ab, v in d.items() if v != 0})
P('Delta := G - Upsilon = (1/3)N - Q: constant part 0, linear part 0 (by (i-b)); quadratic part: nnz %d (Q has %d, N/3 has %d); components k with Delta_k != 0: %d' % (
    sum(len(d) for d in Dl), sum(len(q) for q in U.Q), sum(len(q) for q in G.Q), sum(1 for d in Dl if d)))
DS = g680.QSys([Fr(0)] * n, [[Fr(0)] * n for _ in range(n)], Dl, 'Delta')
# radical of the symmetric bilinear Delta(v,.) : v with Delta(v,w) = 0 for all w   <=> for all k: sum_b Delta_k[a,b] ... linear system
def radical_rank(p):
    blocks = []
    md = lambda x: (int(x.numerator) % p) * pow(int(x.denominator) % p, p - 2, p) % p
    for k in range(n):
        if not Dl[k]: continue
        A = np.zeros((n, n), dtype=np.int64)
        for (a_, b_), v in Dl[k].items():
            if a_ == b_: A[a_, a_] = (2 * md(v)) % p
            else: A[a_, b_] = md(v); A[b_, a_] = md(v)
        A = A[A.any(axis=1)]
        Rm, piv = core.rref_modp(A, p); blocks.append(Rm)
        if len(blocks) >= 8:
            Rm, piv = core.rref_modp(np.vstack(blocks), p); blocks = [Rm]
    Rm, piv = core.rref_modp(np.vstack(blocks), p)
    return len(piv)
rk1 = radical_rank(2147483629); rk2 = radical_rank(2147483549)
P('radical {v: Delta(v,.) = 0}: 216 - rank = %d (rank mod two primes %d, %d) ; coordinates never entering Delta: %s' % (n - rk1, rk1, rk2, [i for i in range(n) if all(not any(i in ab for ab in d) for d in Dl)]))
# Delta on degree classes
for dset, nm in (([1], 'degree 1 (3 invariants)'), ([1, 13], 'degrees 1, 13'), ([1, 2], 'degrees 1, 2')):
    ix = [i for i in range(n) if deg[i] in dset]
    cnt = sum(1 for d in Dl for (a, b) in d if a in ix and b in ix)
    P('   Delta restricted to %s: %d non-zero coefficients' % (nm, cnt))
d1 = [i for i in range(n) if deg[i] == 1]
P('   degree-1 coordinates %s legs %s ; c on them: %s' % (d1, [mb['leg'][i] for i in d1], [str(mb['c'][i]) for i in d1]))
# T0 = G_a e^a uniform
T0 = [{1 << a: Fr(1)} for a in range(14)]; t0c = tables.coords(Gg, meta, T0)
dT0 = DS.Qx(t0c, t0c); dcc = DS.Qx(mb['c'], mb['c'])
P('   Delta(T0,T0) for the uniform T0 = G_a e^a: zero: %s ; Delta(c,c): zero: %s ; non-zero components of Delta(c,c): %s' % (all(x == 0 for x in dT0), all(x == 0 for x in dcc), [(k, deg[k], str(dcc[k])) for k in range(n) if dcc[k] != 0][:8]))
P('   Q(c,c) non-zero comps: %s' % [(k, deg[k], str(x)) for k, x in enumerate(U.Qx(mb['c'], mb['c'])) if x != 0][:8])
P('   N(c,c)/3 non-zero comps: %s' % [(k, deg[k], str(x)) for k, x in enumerate(G.Qx(mb['c'], mb['c'])) if x != 0][:8])
# general degree-1 T = x e_h + y e_tl + z e_I
import sympy as sy
xs = sy.symbols('x y z')
gen = [0] * n
for i, s_ in zip(d1, xs): gen[i] = s_
def quad_sym(S, v):
    res = {}
    for k in range(n):
        acc = 0
        for (a, b), co in S.Q[k].items():
            if v[a] != 0 and v[b] != 0: acc += sy.Rational(co.numerator, co.denominator) * v[a] * v[b]
        acc = sy.expand(acc)
        if acc != 0: res[k] = acc
    return res
dd = quad_sym(DS, gen)
P('   Delta on the general degree-1 invariant T = x b_%d + y b_%d + z b_%d:' % tuple(d1), {k: sy.factor(v) for k, v in dd.items()})
P('   Upsilon-quadratic on it:', {k: sy.factor(v) for k, v in quad_sym(U, gen).items()})
# ---- grade involution: alpha = (-1)^deg ;  F_kappa(alpha T) = -alpha F_(-kappa)(T) ?
okinv = {}
for S in (U, G, Gr):
    ok = True
    for trial in range(2):
        T = [Fr(random.randint(-5, 5), random.randint(1, 3)) for _ in range(n)]; kap = Fr(random.randint(1, 9), 2)
        aT = [(-1) ** deg[i] * T[i] for i in range(n)]
        lhs = S.Fx(aT, kap); rhs = S.Fx(T, -kap)
        ok &= all(lhs[k] == -(-1) ** deg[k] * rhs[k] for k in range(n))
    okinv[S.name] = ok
P('grade involution F_kappa(alpha T) = -alpha F_(-kappa)(T) at 2 random rational points:', okinv)
# ---- stable subspaces
res = {}
for S in (U, G, Gr):
    piv, rows_ = g680.stable_closure(S, lambda s: None)
    coord = all(sum(1 for x in rw if x != 0) == 1 for rw in rows_)
    from collections import Counter
    P('smallest %s-stable subspace containing c: dim %d ; coordinate subspace: %s ; by degree %s ; P classes %s' % (S.name, len(piv), coord, sorted(Counter(deg[i] for i in piv).items()), dict(Counter(mb['Ppar'][i] for i in piv))))
    res[S.name] = (piv, rows_, coord)
P('   same subspace for Upsilon and G: %s ; for G and G_red: %s' % (res['Upsilon'][0] == res['G'][0] and res['Upsilon'][2] and res['G'][2], res['G'][0] == res['G_red'][0]))
# joint stability: is W_G also Upsilon-stable etc.
pickle.dump(dict(al=al, W={k: v[0] for k, v in res.items()}, rowsW={k: v[1] for k, v in res.items()}, Delta=Dl), open(g680.HERE + 'a1_%s.pkl' % tg, 'wb'))
open(g680.HERE + 'out_a1_grad_%s.txt' % tg, 'w').write('\n'.join(out) + '\n')
P('done %.0fs' % (time.time() - t0))
