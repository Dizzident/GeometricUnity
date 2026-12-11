#!/usr/bin/env python3
"""x673 S8: the chirally projected member on the base-momentum sector V^stab (3904 dims per side), lambda = 1/2, scaled integer frame of x668.
Reduced ray-gauge operator  P(s, sig, om) = kappa + N,  N = s A_nu + sig A_I + i om B + C + C_K + A_T/kappa   (all built with O_s = (1 + s Om^) E3A).
Everything modulo two primes = 1 mod 4 (i -> sqrt(-1)); the STRUCTURAL statement N^3 = 0 is proved on the full V in S2 (symbol, A_T) plus the exact
check here that rho(Lambda), rho(K) commute with left multiplication by Omega.  Computed here: rank of the leading matrix A_nu, of N, N^2; N^3 = 0 mod p.
usage: s8_chiral_stab.py side s"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geo, build
from cl import NAX, NM, DIM, JJ
side = sys.argv[1]; s = int(sys.argv[2]) if len(sys.argv) > 2 else 1
out = []
def P(*a):
    st = ' '.join(str(z) for z in a); print(st); out.append(st); sys.stdout.flush()
t0 = time.time()
O = build.Ops(side, 1, need_all_S=False, verbose=False); G = O.G; g = O.g; C = O.C
P('=== x673 S8 chiral member (1 %s Om^) E3A on V^stab, side %s, Gram %s' % ('+' if s > 0 else '-', side, g))
LOm = C.comp(*[C.L(a) for a in range(14)]); ROm = C.comp(*[C.R(a) for a in reversed(range(14))])
m2, c2 = C.comp(LOm, LOm); assert m2 == 0 and len(set(c2.tolist())) == 1
Om2 = int(c2[0]); rt = math.isqrt(Om2); assert rt * rt == Om2
P('Omega^2 = %d, Om^ = Omega/%d ; left and right Omega agree up to the grade sign: %s' % (Om2, rt, bool(np.array_equal(LOm[1], ROm[1] * (1 - 2 * (cl.POP & 1))))))
# full-V operator of left multiplication by Omega (on upper components: same on each leg)
LOmV = sp.csr_matrix((np.tile(LOm[1], NAX), (np.concatenate([b * NM + (JJ ^ LOm[0]) for b in range(NAX)]), np.arange(DIM))), shape=(DIM, DIM), dtype=np.int64)
zz = lambda M: M.nnz == 0 or not M.data.any()
P('rho(Lambda(e_m)) (m = 0..3) and rho(K) (6) commute with left multiplication by Omega (exact, full V): %s' % all(zz(M @ LOmV - LOmV @ M) for M, D in O.Lam + O.K))
def St_Om(c):
    def fn(j, b):
        m1, c1 = C.comp(LOm, C.L(j), C.L(c), C.L(b)); m2_, c2_ = C.comp(C.R(b), C.R(c), C.R(j), ROm); assert m1 == m2_
        return (m1, -(c1 + c2_))
    return C.assemble(fn, [(j, b) for j in range(NAX) for b in range(NAX) if len({j, b, c}) == 3])
axes = (0, 1, 2, 3, 6, 8, 9, 12, 13)
Sc = {c: (rt * O.St[c] + s * St_Om(c)).tocsr() for c in axes}          # = rt x chiral S_tilde(c)
P('chiral symbols built (%.0fs)' % (time.time() - t0))
# algebraic term: A[j,b](X) = -(1/(48 kappa rt^2)) sum_a (12 chat_a / g_a) {Pc G_j G_a G_b, [Pc G_a, X]},  Pc = rt + s Omega
CHAT = [21, 21, 21, 21, 15, 15, 15, 15, 15, 15, 15, 15, 15, 21]
idop = (0, np.ones(NM, dtype=np.int64))
PL = [(rt, idop), (s, LOm)]; PR = [(rt, idop), (s, ROm)]
def At(j, b):
    acc = np.zeros(NM, dtype=np.int64); acc2 = np.zeros(NM, dtype=np.int64); mA = (1 << j) ^ (1 << b); mB = mA ^ (NM - 1)
    def put(m, cf):
        nonlocal acc, acc2
        if m == mA: acc = acc + cf
        elif m == mB: acc2 = acc2 + cf
        else: raise AssertionError
    for a in range(NAX):
        if a == j or a == b: continue
        w = 12 * CHAT[a] // g[a]; assert w * g[a] == 12 * CHAT[a]
        Lj, La, Lb, Rj, Ra, Rb = C.L(j), C.L(a), C.L(b), C.R(j), C.R(a), C.R(b)
        for (f1, P1_) in PL:
            for (f2, P2_) in PL:
                m, cf = C.comp(P1_, Lj, La, Lb, P2_, La); put(m, -w * f1 * f2 * cf)                    # + Pc G3 Pc G_a X   (overall minus)
        for (f1, P1_) in PL:
            for (f2, P2_) in PR:
                # - Pc G3 X Pc G_a : right: X -> X Pc G_a : apply P2_ (right Omega) then R(a)
                m, cf = C.comp(P1_, Lj, La, Lb, Ra, P2_); put(m, +w * f1 * f2 * cf)
                # + Pc G_a X Pc G3 : left Pc G_a ; right X Pc G_j G_a G_b
                m, cf = C.comp(P1_, La, Rb, Ra, Rj, P2_); put(m, -w * f1 * f2 * cf)
        for (f1, P1_) in PR:
            for (f2, P2_) in PR:
                # - X Pc G_a Pc G3 : X -> X Pc G_a Pc G_j G_a G_b
                m, cf = C.comp(Rb, Ra, Rj, P2_, Ra, P1_); put(m, +w * f1 * f2 * cf)
    return [(mA, acc), (mB, acc2)]
rows = []; cols = []; data = []
for j in range(NAX):
    for b in range(NAX):
        if j == b: continue
        for (m, cf) in At(j, b):
            nz = np.nonzero(cf)[0]
            if len(nz): rows.append(j * NM + (nz ^ m)); cols.append(b * NM + nz); data.append(cf[nz])
ATt = sp.csr_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, DIM), dtype=np.int64)
gcdA = int(np.gcd.reduce(np.abs(ATt.data)))
P('A_T tilde built: nnz %d, gcd %d, max |entry|/gcd %d (%.0fs)' % (ATt.nnz, gcdA, int(np.abs(ATt.data).max()) // gcdA, time.time() - t0))
ATt = (ATt / gcdA).astype(np.int64); denAT = Fr(48 * rt * rt, gcdA)        # A = ATt / (denAT kappa)
dat = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x668/inv_%s.pkl' % side, 'rb'))
T = dat['T'].tocsc(); deg = dat['deg']; w = dat['w']; n = T.shape[1]; Tt = T.T.tocsr()
assert all(not (O.K[k][0] @ T).data.any() for k in (0, 1, 3))
PRIMES = [2147483629, 2147483549]
def sqrtm1(p):
    for q in range(2, 1000):
        x = pow(q, (p - 1) // 4, p)
        if x * x % p == p - 1: return x
def modsp(M, p):
    M = M.tocsr().copy(); M.data = M.data % p; return M
def form_mod(X, D, p, right=None):
    """T^t D X (right) T mod p"""
    Y = T if right is None else (right @ T).tocsc()
    assert abs(Y).max() < 2 ** 20          # run 1 reduced this factor mod p first: int64 overflow in the next product (failed_s8_run1_overflow.txt)
    Y = modsp(modsp(X, p) @ Y, p); Y = modsp(D @ Y, p); Z = modsp(Tt @ Y, p)
    return np.asarray(Z.toarray(), dtype=np.int64) % p
def mm(A, B, p):
    A = A % p; B = B % p
    Al, Ah = (A & 0xFFFF).astype(np.float64), (A >> 16).astype(np.float64); Bl, Bh = (B & 0xFFFF).astype(np.float64), (B >> 16).astype(np.float64)
    ll = (Al @ Bl); lh = (Al @ Bh); hl = (Ah @ Bl); hh = (Ah @ Bh)
    assert max(ll.max(), lh.max(), hl.max(), hh.max()) < 2.0 ** 53
    ll = ll.astype(np.int64) % p; mid = (lh.astype(np.int64) % p + hl.astype(np.int64) % p) % p; hh = hh.astype(np.int64) % p
    return (ll + (mid * 65536) % p + (hh * (65536 * 65536 % p)) % p) % p
inv = lambda v, p: pow(int(v) % p, p - 2, p)
fm = lambda q, p: (Fr(q).numerator % p) * inv(Fr(q).denominator, p) % p
res = {}
for p in PRIMES:
    Dp = sp.diags(np.tile(O.pn % p, NAX), dtype=np.int64, format='csr'); Gup = sp.diags(np.array([int(x) % p for x in O.C.G_up('u')], dtype=np.int64), dtype=np.int64, format='csr')
    I_ = sp.identity(DIM, dtype=np.int64, format='csr')
    Gi = form_mod(I_, Gup, p)
    def sig_form(cov):
        F = np.zeros((n, n), dtype=np.int64)
        for c in range(14):
            if cov[c] != 0: F = (F + form_mod(Sc[c], Dp, p) * fm(Fr(cov[c]) / (g[c] * rt), p)) % p
        return F
    FA = sig_form(G.nu); FI = sig_form(G.tr); th3 = [0] * 14; th3[3] = 1; FB = sig_form(th3)
    FC = np.zeros((n, n), dtype=np.int64)
    for m in range(4):
        M, D = O.Lam[m]; FC = (FC + form_mod(Sc[m], Dp, p, right=M) * fm(Fr(1, g[m] * D * rt), p)) % p
    for (ax, kk) in ((6, 2), (8, 4), (9, 5)):
        M, D = O.K[kk]; FC = (FC + form_mod(Sc[ax], Dp, p, right=M) * fm(Fr(1, 2 * g[ax] * D * rt), p)) % p
    FT = form_mod(ATt, Dp, p) * fm(1 / denAT, p) % p
    # G^-1 blockwise (G couples only equal (degree, class))
    lab = deg * 16 + w; Ginv = np.zeros((n, n), dtype=np.int64)
    assert not (Gi[lab[:, None] != lab[None, :]]).any()
    for l in np.unique(lab):
        ix = np.nonzero(lab == l)[0]; blk = Gi[np.ix_(ix, ix)]
        aug = np.concatenate([blk, np.eye(len(ix), dtype=np.int64)], axis=1)
        R_, piv = geo.rref_modp(aug, p); assert piv[:len(ix)] == list(range(len(ix))), 'G singular on a block'
        Ginv[np.ix_(ix, ix)] = R_[:, len(ix):]
    op = lambda F: mm(Ginv, F, p)
    A_, I2_, B_, C_, T_ = op(FA), op(FI), op(FB), op(FC), op(FT)
    rr = dict(rankA=geo.rank_modp(A_, p), rankB=geo.rank_modp(B_, p), rankAI=geo.rank_modp(I2_, p), rankC=geo.rank_modp(C_, p), rankAT=geo.rank_modp(T_, p))
    i_ = sqrtm1(p); pts = []
    for (st, sg_, om, kap) in ((Fr(3, 7), Fr(2, 5), Fr(5, 3), Fr(1)), (Fr(-11, 4), Fr(1, 3), Fr(7, 2), Fr(100)), (Fr(0), Fr(0), Fr(0), Fr(5)), (Fr(2), Fr(0), Fr(0), Fr(5)), (Fr(0), Fr(0), Fr(1), Fr(5))):
        Nm = (A_ * fm(st, p) + I2_ * fm(sg_, p) + B_ * (fm(om, p) * i_ % p) + C_ + T_ * fm(1 / kap, p)) % p
        N2 = mm(Nm, Nm, p); N3 = mm(N2, Nm, p)
        r1 = geo.rank_modp(Nm, p); r2 = geo.rank_modp(N2, p)
        pts.append(((str(st), str(sg_), str(om), str(kap)), r1, r2, not N3.any(), (r2, r1 - 2 * r2, n - 2 * r1 + r2)))
    A2 = mm(A_, A_, p)
    rr['rankA2'] = geo.rank_modp(A2, p); rr['A3zero'] = not mm(A2, A_, p).any()
    res[p] = (rr, pts)
    P('prime %d: ranks on V^stab (dim %d): leading matrix A_nu %d (A_nu^2: %d, A_nu^3 = 0: %s), B %d, A_I %d, C + C_K %d, A_T %d   (%.0fs)' % (p, n, rr['rankA'], rr['rankA2'], rr['A3zero'], rr['rankB'], rr['rankAI'], rr['rankC'], rr['rankAT'], time.time() - t0))
    for pt in pts: P('    (s, sig, om, kappa) = %s: rank N = %d, rank N^2 = %d, N^3 = 0: %s ; Jordan blocks (size 3, 2, 1) = %s' % pt)
P('=> det P(s, sig, om) = kappa^%d for all (s, sig, om): number of exponents 0 although the leading matrix has rank %d; no finite singular point; the' % (n, res[PRIMES[0]][0]['rankA']))
P('   system kappa t + N t = 0 is algebraic-differential with nilpotency index 3: three-step constraint chain t_- = 0 -> t_0 = 0 -> t_+ = 0.')
open('out_s8_chiral_stab_%s_%s.txt' % (side, 'p' if s > 0 else 'm'), 'w').write('\n'.join(out) + '\n')
P('done %.0fs' % (time.time() - t0))
