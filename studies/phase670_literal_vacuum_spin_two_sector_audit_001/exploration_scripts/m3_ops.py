#!/usr/bin/env python3
"""x671 M3: the ray-gauge operator on the multiplicity space U_l (diagonal block D_l), exact integer forms per sector
   (part k/p) x (spatial parity P).  Same operators and conventions as x668/s2_ops.py; only the basis T changes.
Exact checks: closure (each operator maps span(T) into the zero-weight, Casimir = -l(l+1) space and preserves the sector
labels); symmetry types; gradings; (C+C_K) - (C+C_K)^t = 4 A_nu - 2 A_I; G = s x positive Gram.
usage: m3_ops.py side eps l"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geo, build
from cl import NAX, NM, DIM
t0 = time.time(); side = sys.argv[1]; eps = int(sys.argv[2]); l = int(sys.argv[3]); out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
O = build.Ops(side, eps, need_all_S=True); G = O.G; g = O.g; eta = G.eta
dat = pickle.load(open('basis_%s_l%d.pkl' % (side, l), 'rb'))
T = dat['T'].tocsc(); deg = dat['deg']; w = dat['w']; n = T.shape[1]
P('=== x671 M3 diagonal block D_%d, side %s eps %+d ; dim U_l = %d' % (l, side, eps, n))
kp = np.array([0 if d % 4 in (1, 2) else 1 for d in deg]); par3 = np.array([bin(x & 7).count('1') & 1 for x in w]); t3 = (w >> 3) & 1; par = deg % 2
sec = kp * 2 + par3
nuS, nuD = O.sigma_tilde(G.nu); trS, trD = O.sigma_tilde(G.tr)
th3 = [Fr(0)] * 14; th3[3] = Fr(1); bS, bD = O.sigma_tilde(th3)
# ---------- closure (operator level, upper basis; 60 g^{jj} is integral)
Kint = [geo.int_scaled(A) for A in G.K]; rhoK = [geo.rho_sparse(A) for A, D in Kint]; KD = [D for A, D in Kint]
DD = 1
for k in (0, 1, 3): DD = DD * KD[k] // math.gcd(DD, KD[k])
Cas = None
for k, (i, j) in ((0, (0, 1)), (1, (0, 2)), (3, (1, 2))):
    t = (rhoK[k] @ rhoK[k]) * (eta[i] * eta[j] * (DD // KD[k]) ** 2); Cas = t if Cas is None else Cas + t
CasL = (Cas + sp.identity(DIM, dtype=np.int64, format='csr') * (l * (l + 1) * DD * DD)).tocsr()
Kc = rhoK[0 if side == 'T' else 3].tocsr()
Gi60 = sp.diags(np.repeat(np.array([60 // x for x in g], dtype=np.int64), NM), dtype=np.int64, format='csr')
wJ = np.zeros(NM, dtype=np.int64)
for a in range(NAX): wJ ^= ((cl.JJ >> a) & 1) * G.w[a]
wfull = np.concatenate([wJ ^ G.w[b] for b in range(NAX)]); dfull = cl.vdeg()
secfull = np.where((dfull % 4 == 1) | (dfull % 4 == 2), 0, 2) + np.array([bin(x).count('1') & 1 for x in range(8)])[wfull & 7]
def closure(name, Y):
    """Y = (integer multiple of) X T, sparse DIM x n"""
    Y = Y.tocsc(); a = (Kc @ Y).count_nonzero(); b = (CasL @ Y).count_nonzero()
    Yc = Y.tocoo(); nzm = Yc.data != 0; leak = int(np.count_nonzero(secfull[Yc.row[nzm]] != sec[Yc.col[nzm]]))
    return '%s: %s' % (name, 'ok' if (a == 0 and b == 0 and leak == 0) else 'FAIL(%d,%d,%d)' % (a, b, leak))
res = [closure('A_nu', Gi60 @ (nuS @ T)), closure('A_I', Gi60 @ (trS @ T)), closure('B', Gi60 @ (bS @ T)), closure('N', Gi60 @ (O.Nt @ T)), closure('Np', Gi60 @ (O.Npt @ T))]
YC = None
lc = 1
for m in range(4):
    d_ = abs(g[m]) * O.Lam[m][1]; lc = lc * d_ // math.gcd(lc, d_)
for m in range(4):
    M, D = O.Lam[m]; t = (O.St[m] @ (M @ T)) * (lc // (g[m] * D)); YC = t if YC is None else YC + t
res.append(closure('C', Gi60 @ YC))
lk = 1
for (ax, kk) in ((6, 2), (8, 4), (9, 5)):
    d_ = 2 * abs(g[ax]) * O.K[kk][1]; lk = lk * d_ // math.gcd(lk, d_)
YK = None
for (ax, kk) in ((6, 2), (8, 4), (9, 5)):
    M, D = O.K[kk]; t = (O.St[ax] @ (M @ T)) * (lk // (2 * g[ax] * D)); YK = t if YK is None else YK + t
res.append(closure('C_K', Gi60 @ YK))
P('closure of U_l under each operator and sector preservation (exact, operator level):', ' ; '.join(res), '(%.1fs)' % (time.time() - t0))
sym = lambda M: bool((M == M.T).all()); asym = lambda M: bool((M == -M.T).all())
I_ = sp.identity(DIM, dtype=np.int64, format='csr')
for s_ in range(4):
    ix = np.nonzero(sec == s_)[0]; Ts = T[:, ix].tocsc(); Tt = Ts.T.tocsr(); ns = len(ix)
    form = lambda X, R=None: build.safe_form(Tt, O.Dp, X, Ts if R is None else R)
    Gi = build.safe_form(Tt, O.Gup, I_, Ts); BN = form(O.Nt); BNp = form(O.Npt); BAnu = form(nuS); BAI = form(trS); BB = form(bS)
    BC = np.zeros((ns, ns), dtype=np.int64)
    for m in range(4):
        M, D = O.Lam[m]; BC = BC + build.smul(form(O.St[m], (M @ Ts).tocsc()), lc // (g[m] * D))
    BCK = np.zeros((ns, ns), dtype=np.int64)
    for (ax, kk) in ((6, 2), (8, 4), (9, 5)):
        M, D = O.K[kk]; BCK = BCK + build.smul(form(O.St[ax], (M @ Ts).tocsc()), lk // (2 * g[ax] * D))
    Cn = build.smul(BC, lk) + build.smul(BCK, lc); Cd = lc * lk                 # C + C_K = Cn / Cd
    # (C + C_K)^antisym = 2 A_nu - A_I  ;  C_s = C + C_K - 2 A_nu + A_I  over the denominator Dall
    Dall = Cd * nuD * trD // math.gcd(Cd * nuD * trD, 1)
    BCs = build.smul(Cn, Dall // Cd) - build.smul(BAnu, 2 * Dall // nuD) + build.smul(BAI, Dall // trD)
    okal = sym(BCs)
    g_ = int(np.gcd.reduce(np.abs(BCs[BCs != 0]))) if BCs.any() else 1
    BCs = BCs // g_; Csd = Fr(Dall, g_)
    d_ = deg[ix]; p_ = par[ix]; t_ = t3[ix]
    off = lambda M, lab: int(np.count_nonzero((M != 0) & (lab[:, None] != lab[None, :])))
    on = lambda M, lab: int(np.count_nonzero((M != 0) & (lab[:, None] == lab[None, :])))
    Gabs = build.safe_form(Tt, abs(O.Gup), I_, Ts)
    sg = ((1 - 2 * par3[ix]) if side == 'T' else (1 - 2 * t_)) * ((1 - 2 * p_) if eps == 1 else 1)
    okG = bool((Gi == sg[:, None] * Gabs).all()) and int(np.count_nonzero((Gi != 0) & (sg[:, None] != sg[None, :]))) == 0
    P('--- sector (%s,P%s): dim %d [index-3 even %d, odd %d ; Clifford even %d, odd %d]' % ('kp'[s_ // 2], '+-'[s_ % 2], ns, (t_ == 0).sum(), (t_ == 1).sum(), (p_ == 0).sum(), (p_ == 1).sum()))
    P('    symmetric G,N,Np: %s %s %s ; antisymmetric A_nu,A_I,B: %s %s %s ; C_s := C + C_K - 2 A_nu + A_I symmetric (al_nu=4, al_I=-2): %s ; stored / (%s)' % (sym(Gi), sym(BN), sym(BNp), asym(BAnu), asym(BAI), asym(BB), okal, Csd))
    P('    Clifford parity: preserved entries in A_nu,A_I,B,C_s (must be 0): %s ; flipped in G,N,Np: %s | index-3 parity: preserved in B: %d ; flipped in G,N,Np,A_nu,A_I,C_s: %s | degree-changing in G,N,Np: %s' % (
        [on(M, p_) for M in (BAnu, BAI, BB, BCs)], [off(M, p_) for M in (Gi, BN, BNp)], on(BB, t_), [off(M, t_) for M in (Gi, BN, BNp, BAnu, BAI, BCs)], [off(M, d_) for M in (Gi, BN, BNp)]))
    P('    G == s x (positive Gram), s = %s%s: %s ; G-signature (+,-) = (%d,%d) ; max|entries| G %d H %d A %d B %d Cs %d' % ('(-1)^P' if side == 'T' else '(-1)^(index-3)', ' x (-1)^deg' if eps == 1 else '', okG, (sg > 0).sum(), (sg < 0).sum(),
        abs(Gi).max(), abs(2 * BN + BNp).max(), abs(BAnu).max(), abs(BB).max(), abs(BCs).max()))
    np.savez_compressed('ops_%s_eps%d_l%d_sec%d.npz' % (side, eps, l, s_), ix=ix, deg=d_, w=w[ix], t3=t_, par=p_, sg=sg, G=Gi, Hn=2 * BN + BNp, An=BAnu, AIn=BAI, Bn=BB, Csn=BCs,
                        meta=np.array([nuD, trD, bD, Csd.numerator, Csd.denominator], dtype=np.int64))
    P('    (%.1fs)' % (time.time() - t0))
open('out_m3_ops_%s_eps%d_l%d.txt' % (side, eps, l), 'w').write('\n'.join(out) + '\n')
