"""x674 s1: chirally projected members. Exact structure of T_s, of the zeroth-order operator Mhat, and of the frozen pencil.
usage: s1_chiral_exact.py  (writes out_s1_chiral_exact.txt)"""
import sys, time, numpy as np
from fractions import Fraction as Fr
import lib, exact
from lib import *
from exact import *
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
lib.selfcheck(); P('[exact] Clifford relations, Om^2 = 1, Om anticommutes with all gamma_a: True')
Cp = find_C(1); Cm = find_C(-1)
for nm, C, sg in (('C+', Cp, 1), ('C-', Cm, -1)):
    P('[exact] %s: adj(gamma_a) = %+d gamma_a all a: %s ; adj(Om) = -Om: %s ; adj(T_s(a)) = %+d T_s(a) for s=+-: %s' % (nm, sg, all(np.array_equal(cadj(G[a], C), sg * G[a]) for a in range(14)),
      np.array_equal(cadj(OM, C), -OM), sg, all(np.array_equal(cadj(t, C), sg * t) for s in (1, -1) for t in T_chiral(s))))
# ---- B(i): chirality blocks of T_s
for s in (1, -1):
    T = T_chiral(s)
    Ps = I128 + s * OM; Pm = I128 - s * OM
    P('[exact] s=%+d: (1+sOm)gamma_a = gamma_a(1-sOm): %s ; P_s T P_-s = T: %s ; T P_s = 0: %s ; P_-s T = 0: %s ; all products T_a T_b = 0: %s ; rank of each T_a (mod p; <= 64 structurally): %s' % (
        s, all(np.array_equal(Ps @ G[a], G[a] @ Pm) for a in range(14)), all(np.array_equal(Ps @ t @ Pm, 4 * t) for t in T), all(not (t @ Ps).any() for t in T), all(not (Pm @ t).any() for t in T),
        all(not (T[a] @ T[b]).any() for a in range(14) for b in range(14)), sorted(set(rank_mod(t) for t in T))))
P('  => blocks (to,from): only (s,-s) non-zero; (+,+), (-,-) and (-s,s) vanish. One-way, T_s maps S_-s -> S_s.')
# ---- zeroth-order operator
def build(s, mode):
    T = T_chiral(s)
    if mode == 'C+': Ta = [cadj(t, Cp) for t in T]
    elif mode == 'C-': Ta = [cadj(t, Cm) for t in T]
    elif mode == 'RT': Ta = [t.T.copy() for t in T]
    return mass_blocks(T, Ta)
def chir(sz, sn): return chir_proj_V(sz, sn)        # 2*projector
for s in (1, -1):
    for mode in ('C+', 'C-', 'RT'):
        ZZ, ZN, NZb = build(s, mode); M = ZZ + ZN + NZb
        r = [rank_mod(X, lib.P1) for X in (ZZ, ZN, NZb, M)]
        r2 = rank_mod(M, lib.P2)
        kills = not (M @ chir(s, s)).any()
        P('[rank mod p1 (and M mod p2: %d)] s=%+d %s: rank ZZ %d, Z-nu %d, nu-Z %d, total Mhat %d ; Mhat annihilates all chirality-s inputs (exact): %s' % (r2, s, mode, r[0], r[1], r[2], r[3], kills))
        # chirality pattern of blocks: out chirality x in chirality (zeta part / nu part)
        pat = []
        for nm, X in (('ZZ', ZZ), ('ZN', ZN), ('NZ', NZb)):
            for so in (1, -1):
                for si in (1, -1):
                    Y = chir(so, so) @ X @ chir(si, si)
                    if Y.any(): pat.append('%s: in %+d -> out %+d' % (nm, si, so))
        P('    chirality pattern (exact):', '; '.join(pat))
        if mode == 'C+':
            # endomorphism identification out_j <-> zeta_j: Jordan data of Mhat
            M2 = exact_small_matmul(M, M); M3r = None
            rk = [rank_mod(M2, lib.P1)]
            X = M2
            for k in range(3, 6):
                if not X.any(): break
                X = lib.matmul_mod(X, M, lib.P1); rk.append(rank_mod(X, lib.P1))
            P('    as an endomorphism (out_j identified with zeta_j, lower components): ranks of Mhat^k, k=2.. (mod p1):', rk, ' Mhat^2 == 0 exactly:', not M2.any())
P('  structural upper bounds: Z-nu acts on nu_-s only (<= 64); nu-Z lands in one chirality of S (<= 64); ZZ acts on zeta_-s only (<= 896); total <= 960: where the modular rank equals the bound the rank is EXACT.')
# ---- frozen pencil
moms = {'e0 (5, norm +1)': [1] + [0] * 13, 'e1 (5, norm -1)': [0, 1] + [0] * 12, 'I (5, norm -1)': [0] * 13 + [1], 'S12 (9, norm +1)': [0] * 7 + [1] + [0] * 6, 'S01 (9, norm -1)': [0] * 4 + [1] + [0] * 9,
        'e0+2 S12': [1] + [0] * 6 + [2] + [0] * 6, '2e1+S12+3D0': [0, 2] + [0] * 5 + [1, 0, 0, 3, 0, 0, 0], '2e0+e1+e2+S01-S23+D2': [2, 1, 1, 0, 1, 0, 0, 0, 0, -1, 0, 0, 1, 0],
        '3e0+e3+2I+S02+2S13': [3, 0, 0, 1, 0, 1, 0, 0, 2, 0, 0, 0, 0, 2]}
SumT2 = sum(t * t for t in TAU)
def Wq(p): return sum((SumT2 - TAU[a] ** 2) * ETA[a] * p[a] * p[a] for a in range(14))
def analyse(s, mode, pname, p, parts=(1, 1, 1), verbose=True, need_proj=False):
    pp = sum(ETA[a] * p[a] * p[a] for a in range(14))
    S = sigma(p)
    X, D = symbol_inverse(S, pp)
    ZZ, ZN, NZb = build(s, mode); M = parts[0] * ZZ + parts[1] * ZN + parts[2] * NZb
    Nh = exact_small_matmul(X, M)            # Nh = D * sigma^-1 Mhat  (exact integers)
    W = Wq(p)
    w = Fr(4 * W, pp * pp)                   # claim: nonzero eigenvalues n of N satisfy n^2 = -w
    # scaled: Nh^2 + w D^2 ; w D^2 integer?
    wD2 = w * D * D; assert wD2.denominator == 1; wD2 = int(wD2)
    I = np.eye(NV, dtype=np.int64)
    res = {}
    # nilpotency / minimal identity: find smallest k with Nh^k (Nh^2 + wD2) = 0
    Nh2 = None
    kfound = None
    for k in range(0, 7):
        ok, npr = chain_is_zero([(1, [Nh] * (k + 2)), (wD2, ([Nh] * k) if k > 0 else [I])])
        if ok: kfound = k; break
    nil = None
    for k in range(1, 8):
        ok, _ = chain_is_zero([(1, [Nh] * k)])
        if ok: nil = k; break
    # exact trace of Nh^2
    assert int(np.abs(Nh).max()) ** 2 * NV * NV < 2 ** 62
    tr2 = int((Nh * Nh.T).sum()); tr1 = int(np.trace(Nh))
    mult = Fr(-tr2, wD2) if wD2 != 0 else None
    # ranks of powers mod two primes
    rk = []
    for pr in (lib.P1, lib.P2):
        Y = Nh % pr; rr = [rank_mod(Y, pr)]
        for k in range(2, 6):
            Y = lib.matmul_mod(Y, Nh, pr); rr.append(rank_mod(Y, pr))
        rk.append(rr)
    if verbose:
        P('  s=%+d %s parts(ZZ,Znu,nuZ)=%s p=%s: p.p=%d, D=%d (sigma^-1 = X/D exact), W(p)=%d, w=4W/(p.p)^2=%s' % (s, mode, parts, pname, pp, D, W, w))
        P('     [exact, CRT with a priori bound] smallest k with N^k (N^2 + w) = 0: %s ; smallest k with N^k = 0: %s ; tr N = %s ; tr N^2 = %s => number of non-zero eigenvalues = -trN^2/w = %s' % (kfound, nil, Fr(tr1, D), Fr(tr2, D * D), mult))
        P('     [mod p1 | mod p2] ranks of N^k, k=1..5: %s | %s' % (rk[0], rk[1]))
    return dict(Nh=Nh, D=D, wD2=wD2, k=kfound, nil=nil, mult=mult, rk=rk, pp=pp, W=W)
P('\n=== frozen pencil lam*sigma(p) + m*Mhat, m = 1/(4 kappa); N = sigma(p)^-1 Mhat; W(p) := sum_j (sum_a tau_a^2 - tau_j^2) eta_j p_j^2, sum tau^2 = %d' % SumT2)
first = True
for pname, p in moms.items():
    for s, mode in ((1, 'C+'), (1, 'C-'), (-1, 'C+')) if first else ((1, 'C+'),):
        R = analyse(s, mode, pname, p)
        if first and s == 1 and mode == 'C+':
            # massive spectral projector Pi = (-N^2/w)^K ... use K=1 if k (index) <= 2: Pi = -N^2/w requires N^2(N^2+w)=0
            Nh = R['Nh']; D = R['D']; wD2 = R['wD2']
            if R['k'] is not None and R['k'] <= 2:
                N2 = None
                # Pi = -Nh^2/wD2 ; traces of chirality projectors on Pi: tr(Pc Nh Nh)/(-wD2)
                tr = {}
                for nm, Pc in (('zeta_+', chir(1, 1)), ('zeta_-', chir(-1, -1))):
                    for part, sl in (('zeta', slice(0, NZ)), ('nu', slice(NZ, NV))):
                        Q = np.zeros((NV, NV), dtype=np.int64); Q[sl, sl] = Pc[sl, sl]
                        A = exact_small_matmul(Q, Nh)
                        tr[(part, nm[-1])] = Fr(int((A * Nh.T).sum()), -2 * wD2)
                P('     [exact] traces of the chirality/field projectors on the massive spectral projector Pi = -N^2/w (rank %s): ' % R['mult'], {k: str(v) for k, v in tr.items()})
    first = False
P('\n=== switch-off tests at p = e0+2 S12 (s=+1, C+): which blocks are needed')
for parts in ((1, 0, 0), (0, 1, 0), (0, 0, 1), (1, 0, 1), (0, 1, 1), (1, 1, 0)):
    analyse(1, 'C+', 'e0+2 S12', moms['e0+2 S12'], parts)
P('\n=== non-invariant transpose reading R-T (s=+1)')
for pname in ('e0 (5, norm +1)', 'e0+2 S12'):
    p = moms[pname]; pp = sum(ETA[a] * p[a] * p[a] for a in range(14))
    S = sigma(p); X, D = symbol_inverse(S, pp); ZZ, ZN, NZb = build(1, 'RT'); Nh = exact_small_matmul(X, ZZ + ZN + NZb)
    rk = [rank_mod(Nh)]; Y = Nh % lib.P1
    for k in range(2, 6): Y = lib.matmul_mod(Y, Nh, lib.P1); rk.append(rank_mod(Y))
    tr2 = Fr(int((Nh * Nh.T).sum()), D * D)
    P('  R-T p=%s: ranks N^k (mod p1) %s ; tr N^2 = %s  (for comparison -128*4W/(p.p)^2 = %s)' % (pname, rk, tr2, Fr(-128 * 4 * Wq(p), pp * pp)))
# det sigma
P('\n=== det sigma(p) / (p.p)^960 mod p1 (constant => det sigma = c (p.p)^960 on the samples)')
vals = []
for pname, p in list(moms.items())[:6]:
    pp = sum(ETA[a] * p[a] * p[a] for a in range(14))
    A = sigma(p) % lib.P1
    # determinant mod p by elimination
    n = NV; det = 1; A = A.copy()
    for c in range(n):
        nz = np.nonzero(A[c:, c])[0]
        if nz.size == 0: det = 0; break
        i = c + nz[0]
        if i != c: A[[c, i]] = A[[i, c]]; det = -det
        det = det * int(A[c, c]) % lib.P1
        inv = pow(int(A[c, c]), lib.P1 - 2, lib.P1)
        rows = c + 1 + np.nonzero(A[c + 1:, c])[0]
        if rows.size:
            f = (A[rows, c] * inv) % lib.P1
            A[rows, c:] = (A[rows, c:] - (f[:, None] * A[c, c:][None, :]) % lib.P1) % lib.P1
    vals.append(det * pow(pow(pp % lib.P1, 960, lib.P1), lib.P1 - 2, lib.P1) % lib.P1)
P('  values:', vals, ' all equal and non-zero:', len(set(vals)) == 1 and vals[0] != 0)
P('done in %.0fs' % (time.time() - t0))
open('out_s1_chiral_exact.txt', 'w').write('\n'.join(out) + '\n')
