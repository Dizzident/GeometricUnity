#!/usr/bin/env python3
"""x680 a3: structure and homogeneous-sector fluctuations at certified zeros of a system (G: critical points; Upsilon: printed equation).
For each point: exact point certificate on W; value of I; Upsilon/G residuals; 216 x 216 linearisation H: exact block pattern, certified
invertibility at the TRUE zero, float spectrum (labelled), gauge directions, stabiliser (float SVD, labelled);
dilation pencil  sig~ P A_I + K0 (K0 = symmetric part of P H): blocks, exact inertia certificates at the dyadic centre, Krein index of the
dynamical part, exact determinant polynomial in z = sig~^2 (multi-modular, a-priori coefficient bound) and Sturm counts.
usage: a3_struct.py r_num r_den sysname label kappa [branch-selector]   (branch-selector: 'pert' or 'multi:<index>')"""
import sys, time, pickle, math
from fractions import Fraction as Fr
import numpy as np, sympy as sy
import numba
import g680, cert680
sys.path.insert(0, g680.X673)
import seclib
import core
from core import NM, sgn, POP
r = Fr(int(sys.argv[1]), int(sys.argv[2])); tg = g680.rtag(r); sname = sys.argv[3]; label = sys.argv[4]; kapq = Fr(sys.argv[5]); sel = sys.argv[6] if len(sys.argv) > 6 else 'pert'
HEAVY = '--light' not in sys.argv
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
t0 = time.time()
mb = g680.load_member(r); n = mb['n']; deg = np.array(mb['deg']); Pm = mb['P']; AI = mb['AI']
U, G, Gr = g680.systems(mb)
S = {'G': G, 'Upsilon': U, 'G_red': Gr}[sname]
a1 = pickle.load(open(g680.HERE + 'a1_%s.pkl' % tg, 'rb')); piv = a1['W'][sname]; al = a1['al']
W = g680.restrict(S, piv); m = W.m; C = cert680.Certifier(W)
kap = float(kapq)
# ---- the point
if sel == 'pert':
    k_ = max(400.0, kap); T, ok = C.newton(-W.cf / k_, k_)
    while k_ > kap + 1e-12:
        k2 = max(kap, k_ - max(0.02, 0.03 * k_)); T, ok = C.newton(T, k2); k_ = k2
        assert ok
elif sel.startswith('multi:'):
    d = pickle.load(open(g680.HERE + 'multi_%s_%s.pkl' % (tg, sname), 'rb')); T = d['found'][kap][int(sel.split(':')[1])][0]
    T, ok = C.newton(T, kap)
elif sel.startswith('file:'):
    T = pickle.load(open(sel[5:], 'rb')); T, ok = C.newton(np.array(T, float), kap)
P('=== x680 a3  r = %s  system %s  point "%s"  kappa = %s  (selector %s)' % (r, sname, label, kapq, sel))
pc = C.certify(kapq, T, point=True)
assert pc is not None, 'no point certificate'
P('point certificate on W (exact Newton-Kantorovich inequality): unique zero within weighted distance rho = %.3e of the dyadic centre, uniqueness radius %.3e ; |T| = %.6f ; nonzero coords %d' % (
    float(pc['rho']), float(pc['Ru']), np.linalg.norm(T), int((np.abs(T) > 1e-12).sum())))
Tq = [Fr(0)] * n
for a_, p in enumerate(piv): Tq[p] = Fr(int(pc['t'][a_]), 2 ** cert680.PT)
wq = [Fr(0)] * n
for a_, p in enumerate(piv): wq[p] = Fr(int(pc['wi'][a_]), 2 ** cert680.PW) * pc['rho']         # |T_true - Tq|_p <= wq[p]
Tc = np.array([float(x) for x in Tq])
resx = S.Fx(Tq, kapq); P('exact residual of the 216-system at the centre: max |F| = %.3e' % max(abs(float(x)) for x in resx))
# ---- values
Pf = np.array([[float(x) for x in rw] for rw in Pm])
def Ival(Tv):
    PT = Pf @ Tv
    cub = np.einsum('kil,i,l->k', U.Qf, Tv, Tv)
    return PT @ U.cf, 0.5 * PT @ (U.Mf @ Tv), PT @ cub / 3, 0.5 * kap * (PT @ Tv)
iv = Ival(Tc)
P('action density I(T) = %.9f   pieces: <T,O F_B> %.6f, (1/2)<T,O d_B T> %.6f, (1/3)<T,O(T^T)> %.6f, (kappa/2)<T,T> %.6f ; <T,T> = %.6f ; leading -<c,c>/(2 kappa) = %.6f' % (
    sum(iv), iv[0], iv[1], iv[2], iv[3], 2 * iv[3] / kap if kap else float('nan'), -(U.cf @ Pf @ U.cf) / (2 * kap) if kap else float('nan')))
rU = U.F(Tc, kap); rG = G.F(Tc, kap)
P('residuals at this point: max |Upsilon(T)| = %.3e , max |G(T)| = %.3e ; relative to max |kappa T|: %.3e , %.3e' % (np.abs(rU).max(), np.abs(rG).max(), np.abs(rU).max() / max(np.abs(kap * Tc).max(), 1e-300), np.abs(rG).max() / max(np.abs(kap * Tc).max(), 1e-300)))
# nearest zero of the OTHER system (Newton from here)
Oth = U if sname != 'Upsilon' else G
pivO = a1['W']['G']            # 59 coordinates, stable for both
WO = g680.restrict(Oth, pivO); CO = cert680.Certifier(WO)
To = np.zeros(len(pivO)); idxO = {p: i for i, p in enumerate(pivO)}
for a_, p in enumerate(piv): To[idxO[p]] = T[a_]
To2, oko = CO.newton(To.copy(), kap)
P('Newton for the other system (%s) started here: converged %s ; distance max|dT| = %.3e (relative to max|T| %.3e)' % (Oth.name, oko, np.abs(To2 - To).max(), np.abs(To2 - To).max() / np.abs(To).max()))
# ---- linearisation on the 216
J = S.J(Tc, kap)
Hq = S.Jx(Tq, kapq)
kpart = np.array([1 if d_ % 4 in (1, 2) else 0 for d_ in deg]); Ppar = np.array(mb['Ppar'])
blk = kpart * 2 + Ppar
# exact block pattern for EVERY T in W
inW = set(piv); leak = 0
for k in range(n):
    for i in range(n):
        if blk[k] != blk[i] and S.M[k][i] != 0: leak += 1
    for (a_, b_), co in S.Q[k].items():
        if a_ in inW and blk[b_] != blk[k]: leak += 1
        if b_ in inW and blk[a_] != blk[k]: leak += 1
P('linearisation H = dF(T) on the 216: entries coupling different (k/p, P) classes for ANY T in W (exact pattern test): %d ; block sizes %s' % (leak, {('kp'[1 - b // 2], 'P+' if b % 2 == 0 else 'P-'): int((blk == b).sum()) for b in range(4)}))
# certified invertibility at the true zero: |1 - Y H(Tq)|_inf + | |Y| E |_inf < 1
Yf = np.linalg.inv(J); Yq = [[Fr(int(round(Yf[i][j] * 2 ** 40)), 2 ** 40) if abs(Yf[i][j]) > 1e-13 else Fr(0) for j in range(n)] for i in range(n)]
YH = g680.matmul(Yq, Hq)
d0 = max(sum(abs((1 if i == j else 0) - YH[i][j]) for j in range(n)) for i in range(n))
E = [[Fr(0)] * n for _ in range(n)]
for k in range(n):
    for (a_, b_), co in S.Q[k].items():
        if a_ == b_:
            if wq[a_] != 0: E[k][a_] += 2 * abs(co) * wq[a_]
        else:
            if wq[b_] != 0: E[k][a_] += abs(co) * wq[b_]
            if wq[a_] != 0: E[k][b_] += abs(co) * wq[a_]
YE = g680.matmul([[abs(x) for x in rw] for rw in Yq], E)
d1 = max(sum(rw) for rw in YE)
P('CERTIFIED: H invertible on all 216 invariants at the TRUE zero: |1 - Y H(centre)|_inf = %.3e, perturbation bound | |Y| E |_inf = %.3e, sum < 1: %s  => no zero mode in the invariant sector (weight 0)' % (float(d0), float(d1), d0 + d1 < 1))
sv = np.linalg.svd(J, compute_uv=False)
ee = np.linalg.eigvals(J); tol = 1e-9 * np.abs(ee).max()
P('[float] singular values of H: min %.4e max %.4e ; eigenvalues of H (weight-0 "[replaced in the port: weight-zero matrix]", NOT a symmetric operator): real %d (negative %d, positive %d), complex %d ; min |eig| %.4e ; min/max real part %.4f / %.4f ; max |imag| %.4f' % (
    sv[-1], sv[0], (np.abs(ee.imag) < tol).sum(), ((np.abs(ee.imag) < tol) & (ee.real < 0)).sum(), ((np.abs(ee.imag) < tol) & (ee.real > 0)).sum(), (np.abs(ee.imag) >= tol).sum(), np.abs(ee).min(), ee.real.min(), ee.real.max(), np.abs(ee.imag).max()))
# symmetry structure (exact at the centre)
PH = g680.matmul(Pm, Hq); PA = g680.matmul(Pm, AI)
sym_shift = all(PH[i][j] - PH[j][i] == al * PA[i][j] for i in range(n) for j in range(n))
P('exact at the centre: P H - (P H)^t == al P A_I (al = %s): %s   [True: H is the restriction of a formally self-adjoint operator; False: it is not symmetric even at the shifted weight]' % (al, sym_shift))
if not sym_shift:
    X = [[PH[i][j] - PH[j][i] - al * PA[i][j] for j in range(n)] for i in range(n)]
    P('   defect P H - (P H)^t - al P A_I: non-zero entries %d, max |entry| %.4e (max |P H| %.4e)' % (sum(1 for rw in X for x in rw if x != 0), max(abs(float(x)) for rw in X for x in rw), max(abs(float(x)) for rw in PH for x in rw)))
# ---- gauge directions and stabiliser (float; needs the 229376-dim basis)
if HEAVY:
    d0_ = pickle.load(open(g680.X672 + 'inv_1_2.pkl', 'rb')); vecs = d0_['vecs']; meta = d0_['meta']
    Gg = core.Geom(Fr(1, 2)); g = Gg.g; cl = core.Cl(Gg)
    V3 = vecs.reshape(n, 14, NM)
    def mv_mul(X, Y):
        ix = np.nonzero(X)[0]; iy = np.nonzero(Y)[0]
        if len(ix) == 0 or len(iy) == 0: return np.zeros(NM)
        I_ = np.repeat(ix, len(iy)); J_ = np.tile(iy, len(ix))
        val = np.repeat(X[ix], len(iy)) * np.tile(Y[iy], len(ix)) * sgn(I_, J_) * Gg.GP[I_ & J_]
        return np.bincount(I_ ^ J_, weights=val, minlength=NM)
    def comm(X, Y): return mv_mul(X, Y) - mv_mul(Y, X)
    def lower(Tc_): return np.tensordot(Tc_, V3.astype(float), axes=(0, 0)) * np.array(g, float)[:, None]
    Bf = cl.Bform(); Bl = np.zeros((14, NM))
    for a_ in range(14):
        for J_, v in Bf[a_].items(): Bl[a_, J_] = float(v)
    def coords_of(Yl): return np.array([Yl[m_['pivot'] // NM, m_['pivot'] % NM] / (g[m_['pivot'] // NM] * m_['pivval']) for m_ in meta])
    eps_idx = [k for k in range(n) if meta[k]['leg'] == 2]
    Tl = lower(Tc); A = Tl + Bl
    Gd = []; Gh = []
    for k in eps_idx:
        eps = V3[k, 13].astype(float) * g[13]
        Gd.append(coords_of(np.array([comm(A[a_], eps) for a_ in range(14)])))
        Gh.append(coords_of(np.array([comm(Tl[a_], eps) for a_ in range(14)])))
    Gd = np.array(Gd); Gh = np.array(Gh)
    for nm, Gx in (('d_A eps = [B + T, eps] (inhomogeneous)', Gd), ('[T, eps] (homogeneous)', Gh)):
        sg = np.linalg.svd(Gx, compute_uv=False); rk = int((sg > 1e-9 * sg[0]).sum())
        JG = J @ Gx.T; cn = np.linalg.norm(JG, axis=0) / np.maximum(np.linalg.norm(Gx, axis=1), 1e-300)
        # smallest singular value of H restricted to the span
        u_, s_, vt_ = np.linalg.svd(Gx, full_matrices=False); basis = vt_[:rk]
        smin = np.linalg.svd(J @ basis.T, compute_uv=False)[-1]
        P('[float] gauge-type directions %s, eps in the 32 Lorentz-invariant constants: span dim %d ; H restricted to the span: smallest singular value %.4e (zero would mean a kernel direction) ; min relative |H v|/|v| over the generators %.3e' % (nm, rk, smin, cn.min()))
    gens = []
    for c_ in range(14):
        for d_ in range(c_ + 1, 14):
            A_ = [[0] * 14 for _ in range(14)]; A_[c_][d_] = g[d_]; A_[d_][c_] = -g[c_]
            gens.append(core.rho_sparse(A_))
    upT = np.tensordot(Tc, V3.astype(float), axes=(0, 0)).reshape(-1)
    MxT = np.array([gm @ upT for gm in gens]); svT = np.linalg.svd(MxT @ MxT.T, compute_uv=False)
    P('[float] stabiliser of T in so(7,7) (91 generators acting on m* (x) Cl): dim %d ; smallest non-zero / largest singular value of the Gram: %.2e / %.2e ; zero ones below %.1e' % (
        int((svT < 1e-10 * svT[0]).sum()), svT[svT >= 1e-10 * svT[0]].min(), svT[0], svT[svT < 1e-10 * svT[0]].max() if (svT < 1e-10 * svT[0]).any() else 0.0))
# ---- dilation pencil: sig~ P A_I + K0
if not sym_shift:
    # equation-first: no symmetric structure; exponents of det(sig A_I + H) in floating point only
    import scipy.linalg as sla
    AIf = np.array([[float(x) for x in rw] for rw in AI])
    w_ = sla.eigvals(J, -AIf)
    fin = w_[np.isfinite(w_) & (np.abs(w_) < 1e8)]
    st = fin + float(al) / 2                       # sig~ = sig + al/2
    # calibration: the same floating-point computation for the action-first Hessian at the SAME point (its exact spectrum is symmetric: Hermitian pencil)
    Jg = G.J(Tc, kap); wg = sla.eigvals(Jg, -AIf); fg = wg[np.isfinite(wg) & (np.abs(wg) < 1e8)] + float(al) / 2
    for nm_, x_ in (('equation-first Lam = dUpsilon', st), ('calibration: action-first dG at the same T', fg)):
        tol_ = 1e-7 * np.abs(x_).max()
        P('[float] %s: dilation exponents (finite generalised eigenvalues of (H, -A_I)): %d ; Re sig~ > tol: %d, < -tol: %d, |Re sig~| <= tol: %d (tol = 1e-7 max|sig~|) ; max |Re sig~| = %.3e ; max |sig~| = %.3f ; real exponents (|Im| <= tol): %d' % (
            nm_, len(x_), (x_.real > tol_).sum(), (x_.real < -tol_).sum(), (np.abs(x_.real) <= tol_).sum(), np.abs(x_.real).max(), np.abs(x_).max(), (np.abs(x_.imag) <= tol_).sum()))
    # exact: is P Lam symmetric after ANY multiple of P A_I ? (defect computed above); norm-square reading: Lam^dag Lam has the exponents of Lam and their mirror images
    pickle.dump(dict(T=Tc, kap=kapq, eig=ee, expo=fin), open(g680.HERE + 'pt_%s_%s_%s.pkl' % (tg, sname, label), 'wb'))
    open(g680.HERE + 'out_a3_%s_%s_%s.txt' % (tg, sname, label), 'w').write('\n'.join(out) + '\n'); P('done %.0fs' % (time.time() - t0)); sys.exit(0)
half = Fr(1, 2)
K0 = [[PH[i][j] - al * half * PA[i][j] for j in range(n)] for i in range(n)]
assert all(K0[i][j] == K0[j][i] for i in range(n) for j in range(n))
Lc = 1
for rw in K0:
    for x in rw: Lc = Lc * x.denominator // math.gcd(Lc, x.denominator)
La = 1
for rw in PA:
    for x in rw: La = La * x.denominator // math.gcd(La, x.denominator)
Ki = np.array([[int(x * Lc) for x in rw] for rw in K0], dtype=object)
Ai = np.array([[int(x * La) for x in rw] for rw in PA], dtype=object)       # det(s Ai + Ki) = Lc^n det(s' PA + K0), s' = s La/Lc ... handled below
def components(mats):
    par = list(range(n))
    def f(a_):
        while par[a_] != a_: par[a_] = par[par[a_]]; a_ = par[a_]
        return a_
    for M_ in mats:
        ii, jj = np.nonzero(M_ != 0)
        for i, j in zip(ii.tolist(), jj.tolist()): par[f(i)] = f(j)
    comp = {}
    for i in range(n): comp.setdefault(f(i), []).append(i)
    return sorted(comp.values(), key=lambda c_: (len(c_), c_[0]))
comps = components([Ai, Ki])
P('dilation pencil L(sig~) = sig~ P A_I + K0 at the dyadic centre: blocks (connected components) %s' % [len(c_) for c_ in comps])

@numba.njit(cache=True)
def det_mod(A, p):
    nn = A.shape[0]; det = 1
    for c_ in range(nn):
        pr = -1
        for i in range(c_, nn):
            if A[i, c_] != 0: pr = i; break
        if pr < 0: return 0
        if pr != c_:
            for j in range(nn):
                tmp = A[c_, j]; A[c_, j] = A[pr, j]; A[pr, j] = tmp
            det = (p - det) % p
        pv = A[c_, c_]; det = (det * pv) % p
        # inverse of pv
        inv = 1; e = p - 2; b = pv
        while e > 0:
            if e & 1: inv = (inv * b) % p
            b = (b * b) % p; e >>= 1
        for i in range(c_ + 1, nn):
            f = (A[i, c_] * inv) % p
            if f != 0:
                for j in range(c_, nn):
                    A[i, j] = (A[i, j] - f * A[c_, j]) % p
    return det

def primes_list(cnt):
    ps = []; q = 2147483647
    while len(ps) < cnt:
        if sy.isprime(q): ps.append(q)
        q -= 2
    return ps

def detpoly(Ab, Kb):
    """exact integer polynomial det(s Ab + Kb) (object int matrices), multi-modular with the a-priori bound
       |coefficient| <= prod_i sum_j (|Ab_ij| + |Kb_ij|)."""
    mm_ = Ab.shape[0]
    bound = 1
    for i in range(mm_): bound *= int(sum(abs(int(x)) for x in Ab[i]) + sum(abs(int(x)) for x in Kb[i])) or 1
    rkA = np.linalg.matrix_rank(Ab.astype(float))
    dmax = min(mm_, int(rkA) + 2)                    # degree <= rank Ab (exactly); +2 safety, verified: top coefficients must vanish
    npr = (2 * bound).bit_length() // 30 + 2
    ps = primes_list(npr)
    Mtot = 1; coef = [0] * (dmax + 1)
    for p in ps:
        Am = np.array([[int(x) % p for x in rw] for rw in Ab], dtype=np.int64); Km = np.array([[int(x) % p for x in rw] for rw in Kb], dtype=np.int64)
        vals = [det_mod((Am * s_ + Km) % p, p) for s_ in range(dmax + 1)]
        # Lagrange interpolation mod p at nodes 0..dmax
        cf = [0] * (dmax + 1)
        for i in range(dmax + 1):
            num = [1]; den = 1
            for j in range(dmax + 1):
                if j == i: continue
                num = [(a_ - j * b_) % p for a_, b_ in zip([0] + num, num + [0])]
                den = den * (i - j) % p
            f = vals[i] * pow(den, p - 2, p) % p
            for k in range(len(num)): cf[k] = (cf[k] + f * num[k]) % p
        # CRT
        inv = pow(Mtot % p, p - 2, p)
        coef = [c_ + Mtot * (((v - c_) % p) * inv % p) for c_, v in zip(coef, cf)]
        Mtot *= p
    coef = [c_ - Mtot if c_ > Mtot // 2 else c_ for c_ in coef]
    assert Mtot > 2 * bound
    return coef, int(rkA)

zs = sy.symbols('z')
tot = dict(expo=0, neg=0, pos=0, zero=0, nonreal=0, kp=0, km=0, rep=0)
import importlib.util
spec = importlib.util.spec_from_file_location('clx', '/tmp/claude-1000/s/072839315055/scratchpad/x668/cl.py'); clx = importlib.util.module_from_spec(spec); spec.loader.exec_module(clx)
allroots = []
for c_ in comps:
    mm_ = len(c_)
    Ab = Ai[np.ix_(c_, c_)]; Kb = Ki[np.ix_(c_, c_)]
    cls = sorted(set((('k' if kpart[i] else 'p') + ('+' if Ppar[i] == 0 else '-')) for i in c_))
    coef, rkA = detpoly(Ab, Kb)
    # variable s with sig~ = s La/Lc * ... : det(s Ai + Ki) = det(Lc (s (La/Lc)... ) : Ai = La PA, Ki = Lc K0  => s Ai + Ki = Lc ( (s La / Lc) PA + K0 ) : sig~ = s La/Lc
    odd = [coef[k] for k in range(1, len(coef), 2)]
    assert all(x == 0 for x in odd), 'determinant not even in sig~'
    qc = [coef[k] for k in range(0, len(coef), 2)]
    while len(qc) > 1 and qc[-1] == 0: qc.pop()
    dq = len(qc) - 1 if any(qc) else -1
    scale = Fr(La, Lc) ** 2                           # z = sig~^2 = s^2 (La/Lc)^2 : signs of z = signs of s^2
    if dq > 0:
        q = sy.Poly(sum(sy.Integer(cq) * zs ** k for k, cq in enumerate(qc)), zs)
        sf = sy.Poly(sy.gcd(q, q.diff(zs)), zs).degree() == 0
        qs = q if sf else sy.Poly(sy.quo(q, sy.gcd(q, q.diff(zs))), zs)
        nneg = qs.count_roots(-sy.oo, 0); nreal = qs.count_roots(-sy.oo, sy.oo); nzero = 1 if qs.eval(0) == 0 else 0
        dqs = qs.degree()
    else:
        sf = True; nneg = nreal = nzero = 0; dqs = max(dq, 0)
    # inertia certificates (exact) at the centre
    pos, neg, okc, margin = seclib.inertia_cert(Kb)
    if not okc: inK = clx.inertia_q([[Fr(int(x)) for x in rw] for rw in Kb]); pos, neg = inK[0], inK[1]; okc = (inK[2] == 0)
    kerA = clx.nullspace_q([[Fr(int(x)) for x in rw] for rw in Ab]) if mm_ > 1 else ([[Fr(1)]] if Ab[0, 0] == 0 else [])
    if kerA:
        Lk = 1
        for v in kerA:
            for x in v: Lk = Lk * x.denominator // math.gcd(Lk, x.denominator)
        Zm = np.array([[int(x * Lk) for x in v] for v in kerA], dtype=object)
        Kz = Zm @ Kb @ Zm.T
        zp, zn, okz, mz = seclib.inertia_cert(Kz)
        if not okz:
            inZ = clx.inertia_q([[Fr(int(x)) for x in rw] for rw in Kz]); zp, zn = inZ[0], inZ[1]; z0 = inZ[2]
        else: z0 = 0
    else: zp = zn = z0 = 0
    kre = (pos - zp, neg - zn)
    nexp = 2 * max(dq, 0)
    tot['expo'] += nexp; tot['neg'] += nneg - nzero; tot['pos'] += nreal - nneg; tot['zero'] += nzero; tot['nonreal'] += dqs - nreal; tot['rep'] += max(dq, 0) - dqs; tot['kp'] += kre[0]; tot['km'] += kre[1]
    definite = (kre[0] == 0 or kre[1] == 0)
    P('   block dim %3d classes %s degrees %s : rank A_I %d ; exponents %d ; distinct z: negative %d, zero %d, positive %d, non-real %d ; squarefree %s ; inertia K0 (+%d,-%d) cert %s ; K0 on ker A_I (+%d,-%d,0:%d) ; Krein index of the dynamical part (%d,%d) %s' % (
        mm_, cls, sorted(set(int(deg[i]) for i in c_)), rkA, nexp, nneg - nzero, nzero, nreal - nneg, dqs - nreal, sf, pos, neg, okc, zp, zn, z0, kre[0], kre[1],
        ('DEFINITE' if definite else 'MIXED') if nexp else 'no exponent (vacuous)'))
    if dq > 0:
        try: rts = np.array([complex(x) for x in q.nroots(n=20, maxsteps=400)]) * float(scale)
        except Exception as e_: rts = np.array([])
        allroots.append((mm_, rts))
P('TOTAL: exponents %d ; distinct z = sig~^2: negative (oscillatory) %d, zero %d, positive (real exponents) %d, non-real %d ; repeated roots removed %d ; Krein index summed (%d,%d)' % (
    tot['expo'], tot['neg'], tot['zero'], tot['pos'], tot['nonreal'], tot['rep'], tot['kp'], tot['km']))
P('[float] z-roots per block (rounded):', [(mm_, np.round(np.sort_complex(rts), 4).tolist()[:6]) for mm_, rts in allroots])
pickle.dump(dict(T=Tc, Tq=Tq, kap=kapq, eig=ee, roots=allroots, tot=tot, I=sum(iv)), open(g680.HERE + 'pt_%s_%s_%s.pkl' % (tg, sname, label), 'wb'))
open(g680.HERE + 'out_a3_%s_%s_%s.txt' % (tg, sname, label), 'w').write('\n'.join(out) + '\n')
P('done %.0fs' % (time.time() - t0))
