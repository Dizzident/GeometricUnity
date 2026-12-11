#!/usr/bin/env python3
"""x672 step 1: geometry, invariants, validation of the homogeneous calculus (exact).  usage: s1_setup.py lam_num lam_den"""
import sys, time, pickle, random
from fractions import Fraction as Fr
import numpy as np
import core
from core import Cl, NM
lam = Fr(int(sys.argv[1]), int(sys.argv[2])); tag = '%d_%d' % (lam.numerator, lam.denominator)
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
G = core.Geom(lam); cl = Cl(G); g = G.g
P('=== x672 s1  lambda =', lam, ' Gram:', g, ' signature', (G.sig.count(1), G.sig.count(-1)), ' axis scales:', [str(x) for x in G.sc[:14]])
R = G.riemann()
Ric = [[sum(R[(a, b)][a, c] for a in range(14)) for c in range(14)] for b in range(14)]
offd = any(Ric[b][c] != 0 for b in range(14) for c in range(14) if b != c)
P('Ricci diagonal in the frame:', not offd, '; Ric_bb/g_b =', [str(Fr(Ric[b][b]) / g[b]) for b in range(14)])
Rs = sum(Fr(Ric[b][b]) / g[b] for b in range(14)); P('scalar curvature R =', Rs)
# sigma covariance
ok = True
for A in G.K + G.Lam:
    s = cl.sigma(A)
    for f in range(14):
        lhs = cl.comm(s, {1 << f: Fr(1)})
        rhs = {(1 << d): Fr(A[d][f]) for d in range(14) if A[d][f] != 0}
        if lhs != rhs: ok = False
P('[sigma(A),G_f] = G_d A^d_f for the 6 isotropy and 14 Nomizu matrices:', ok)
Bf = cl.Bform()
P('B = sigma o Lambda: nonzero legs', [a for a in range(14) if Bf[a]], ' so(1,3)-equivariant:', all(not any(cl.Hact(k, Bf)) for k in range(6)))
# F_B two ways: Wang formula vs sigma(R)
FB = cl.curv(Bf)
FB2 = {}
for a in range(14):
    for b in range(a + 1, 14):
        X = cl.sigma([[R[(a, b)][c, d] for d in range(14)] for c in range(14)])
        if X: FB2[(a, b)] = X
P('Wang curvature of B == sigma(R(e_a,e_b)) (F_ab = (1/4) R_cdab G^c G^d):', FB == FB2, ' nonzero components', len(FB))
EF = cl.E3(FB)
P('E3A(F_B)_j as multiple of G_j:', [(str(EF[j].get(1 << j, 0)) if set(EF[j].keys()) <= {1 << j} else 'NOT PROPORTIONAL') for j in range(14)])
P('  predicted -(Ric_j/g_j - R/2):', [str(-(Fr(Ric[j][j]) / g[j] - Rs / 2)) for j in range(14)])
EC = cl.E3(FB, cL=1, cR=-1)
P('E3C(F_B) = sum_{a<b} [G_jab, F^ab] == 0 :', all(not x for x in EC))
# invariants
vecs, meta = core.invariants(G, P)
n = len(vecs)
wc = core.weight_count()
deg = [m['deg'] for m in meta]
bydeg = [deg.count(k) for k in range(15)]
P('dim by Clifford degree:', bydeg, ' total', n)
P('weight formula: tangent leg', wc['tangent'], sum(wc['tangent']), ' fibre leg', wc['fibre'], sum(wc['fibre']), ' agree:', [a + b for a, b in zip(wc['tangent'], wc['fibre'])] == bydeg)
P('by leg (0 tangent, 1 traceless fibre, 2 trace):', {l: sum(1 for m in meta if m['leg'] == l) for l in (0, 1, 2)})
P('by (T,P) class:', {c: sum(1 for m in meta if (m['T'], m['P']) == c) for c in [(0, 0), (1, 0), (0, 1), (1, 1)]})
kk = [1 if d % 4 in (1, 2) else 0 for d in deg]
P('k-part (degree 1,2 mod 4):', sum(kk), ' p-part:', n - sum(kk), ' ; odd degree:', sum(d % 2 for d in deg), ' even:', n - sum(d % 2 for d in deg))
P('k and P-even:', sum(1 for m, k_ in zip(meta, kk) if k_ and m['P'] == 0), ' k and P-odd:', sum(1 for m, k_ in zip(meta, kk) if k_ and m['P'] == 1))
P('nnz of basis:', int(np.count_nonzero(vecs)), ' max |entry|', int(np.abs(vecs).max()))
pickle.dump(dict(vecs=vecs, meta=meta, lam=lam, g=g), open('inv_%s.pkl' % tag, 'wb'))
# ---- validation of d_B: d_B d_B T = [F_B, T]
random.seed(5)
def dB3(w):
    """(d_B w)_abc = cyc( [B_a, w_bc] - C_ab^d w_dc )"""
    def W(a, b):
        if a == b: return {}
        return w.get((a, b), {}) if a < b else Cl.scale(w.get((b, a), {}), -1)
    def f(a, b, c):
        X = {}
        for (x, y, z) in ((a, b, c), (b, c, a), (c, a, b)):
            if Bf[x] and W(y, z): X = Cl.add(X, cl.comm(Bf[x], W(y, z)))
            for d in range(14):
                if G.C[x, y, d] != 0 and W(d, z): X = Cl.add(X, W(d, z), -G.C[x, y, d])
        return X
    return f
def Fc(a, b): return FB.get((a, b), {}) if a < b else Cl.scale(FB.get((b, a), {}), -1)
idx = random.sample(range(n), 6)
okd = True; ntr = 0
for i in idx:
    T = core.to_oneform(G, vecs[i])
    d1 = cl.dB(T, Bf); f3 = dB3(d1)
    trip = random.sample([(a, b, c) for a in range(14) for b in range(a + 1, 14) for c in range(b + 1, 14)], 25)
    trip += [(0, 1, 13), (0, 4, 7), (0, 1, 4), (4, 7, 10)]
    for (a, b, c) in trip:
        lhs = f3(a, b, c)
        rhs = {}
        for (x, y, z) in ((a, b, c), (b, c, a), (c, a, b)):
            if Fc(x, y) and T[z]: rhs = Cl.add(rhs, cl.comm(Fc(x, y), T[z]))
        ntr += 1
        if lhs != rhs: okd = False
P('d_B d_B T = [F_B ^ T] on %d (basis element, triple) samples (basis elements %s; degrees %s):' % (ntr, idx, [deg[i] for i in idx]), okd)
# Bianchi d_B F_B = 0
f3 = dB3(FB)
P('Bianchi d_B F_B = 0 on all 364 triples:', all(not f3(a, b, c) for a in range(14) for b in range(a + 1, 14) for c in range(b + 1, 14)))
# Wang curvature of B+T == F_B + d_B T + T^T
T = core.of_add(core.to_oneform(G, vecs[idx[0]]), core.to_oneform(G, vecs[idx[1]]), 2)
lhs = cl.curv(core.of_add(Bf, T)); rhs = core.tw_add(core.tw_add(FB, cl.dB(T, Bf)), cl.wedge(T))
P('Wang curvature of B+T == F_B + d_B T + T^T :', lhs == rhs)
# degree-one ansatz
T0 = [{1 << a: Fr(1)} for a in range(14)]
P('T0 = G_a e^a equivariant:', all(not any(cl.Hact(k, T0)) for k in range(6)), ' ; d_B T0 = 0:', not cl.dB(T0, Bf))
E2 = cl.E3(cl.wedge(T0))
P('E3A(T0^T0)_j / G_j:', sorted(set(str(E2[j].get(1 << j)) for j in range(14))), ' proportional:', all(set(E2[j].keys()) == {1 << j} for j in range(14)))
open('out_s1_%s.txt' % tag, 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
