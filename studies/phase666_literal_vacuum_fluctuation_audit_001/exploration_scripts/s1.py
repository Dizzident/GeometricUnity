#!/usr/bin/env python3
"""x667 S1: the algebraic (zeroth-order) operators at T0 = x0 Gamma_a e^a, exact, on all of V (229376 dims).
   N1  : t -> E3A(Gamma^t + t^Gamma)                 (theory II, x0 = n_E = 1)
   N1' : <s,N1' t> = <Gamma, E3A(s^t + t^s)>
   Hess1 = (2 N1 + N1')/3  (N1 turns out G-symmetric)  (theory I)
   M_I = n_E x0 (Hess1 - c),  M_II = n_E x0 (N1 - c),  c = -kappa/(n_E x0) = 312 - 15/(2 L x0^2)  (eps=+1).
usage: s1.py [sig] [eps]   sig in {86, 68, 77}
"""
import sys, time, random, math
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, ref
from cl import NAX, NM, DIM, POP, JJ
t0 = time.time()
sigarg = sys.argv[1] if len(sys.argv) > 1 else '86'
eps = int(sys.argv[2]) if len(sys.argv) > 2 else 1
if sigarg == '86': sig = cl.sig86()
elif sigarg == '68': sig = [-x for x in cl.sig86()]
elif sigarg == '77': sig = [1] * 7 + [-1] * 7
else: raise SystemExit('sig?')
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
P('=== x667 S1  signature', sigarg, 'signs', sig, 'eps', eps)
C = cl.Cl(sig, eps)
Ginv = C.ginv_diag()
N1 = (Ginv @ C.N_tilde()).tocsr(); N1p = (Ginv @ C.Np_tilde()).tocsr()
P('N1 nnz', N1.nnz, ' N1p nnz', N1p.nnz, ' (%.1fs)' % (time.time() - t0))
vdeg = cl.vdeg(); vpar = cl.vpar()
T0 = C.T0_up()
# --- control 1: T0 eigenvector
r1 = N1 @ T0; r2 = N1p @ T0
def prop(v, w):
    nz = np.nonzero(w)[0]; q = Fr(int(v[nz[0]]), int(w[nz[0]]))
    return q if np.array_equal(v * q.denominator, w * q.numerator) else None
P('control: N1 T0 =', prop(r1, T0), '* T0 ; N1p T0 =', prop(r2, T0), '* T0   (x666/phase665: E3A(T^T) = 312 => 624)')
# --- control 2: reference implementation on random sparse vectors
R = ref.RefCl(sig, eps)
random.seed(11)
def rand_vec(nnz=6, degs=None):
    v = {}
    while len(v) < nnz:
        b = random.randrange(NAX); J = random.randrange(NM)
        if degs is not None and POP[J] not in degs: continue
        v[b * NM + J] = random.randint(-3, 3) or 1
    return v
def dense(v):
    x = np.zeros(DIM, dtype=np.int64)
    for k, val in v.items(): x[k] = val
    return x
def sparse_of(x):
    nz = np.nonzero(x)[0]; return {int(k): Fr(int(x[k])) for k in nz}
ok_N = ok_Np = True
for trial in range(4):
    tv = rand_vec(5, degs=(0, 1, 2, 3, 4, 5, 12, 13, 14) if trial < 2 else None); sv = rand_vec(5)
    t_low = R.from_up(tv.items()); s_low = R.from_up(sv.items())
    refN = R.to_up(R.E3A(R.sym_wedge(R.T0(), t_low)))
    fast = sparse_of(N1 @ dense(tv))
    if refN != fast: ok_N = False
    lhs = R.pair(s_low, R.from_up(sparse_of(N1p @ dense(tv)).items()))
    rhs = R.pair(R.T0(), R.E3A(R.sym_wedge(s_low, t_low)))
    if lhs != rhs: ok_Np = False
P('control: fast N1 == reference E3A(T0^t+t^T0) on 4 random sparse t:', ok_N)
P('control: <s,N1p t> == <T0,E3A(s^t+t^s)> on 4 random sparse (s,t):', ok_Np)
# --- structure
def offdeg(M):
    Mc = M.tocoo(); return int(np.count_nonzero(vdeg[Mc.row] != vdeg[Mc.col]))
def offpar(M):
    Mc = M.tocoo(); return int(np.count_nonzero(vpar[Mc.row] != vpar[Mc.col]))
P('entries of N1 changing Clifford degree:', offdeg(N1), ' ; changing multi-parity K:', offpar(N1))
P('entries of N1p changing Clifford degree:', offdeg(N1p), ' ; changing multi-parity K:', offpar(N1p))
for form in ('u', 'gl'):
    G = C.G_up(form).astype(np.int64); Gd = sp.diags(G, dtype=np.int64, format='csr')
    A = (Gd @ N1); B = (Gd @ N1p)
    P('real form %s: G N1 symmetric: %s ; G N1p symmetric: %s' % (form, (A - A.T).count_nonzero() == 0, (B - B.T).count_nonzero() == 0))
# --- intertwiners
W = C.Wd(); Cc = C.Cd()
ldeg = POP
def eig_on(M, X, shift):
    """M X = X diag(lam[deg]) ?  returns dict degree(of V) -> eigenvalue or None"""
    MX = (M @ X).tocsc(); Xc = X.tocsc(); lam = {}; good = True
    for k in range(NAX + 1):
        cols = np.nonzero(ldeg == k)[0]
        kv = k + shift
        if kv < 0 or kv > NAX: continue
        # eigenvalue from first nonzero entry
        A = MX[:, cols]; Bm = Xc[:, cols]
        if Bm.nnz == 0: continue
        Bc = Bm.tocoo(); i0, j0, v0 = Bc.row[0], Bc.col[0], Bc.data[0]
        q = Fr(int(A[i0, j0]), int(v0))
        D = A * q.denominator - Bm * q.numerator
        D.eliminate_zeros()
        if D.nnz != 0: good = False; lam[kv] = None
        else: lam[kv] = q
    return lam, good
res = {}
for name, M in (('N1', N1), ('N1p', N1p)):
    bW, g1 = eig_on(M, W, +1)      # W: L^{k-1} -> V_k  : eigenvalue b_k on the L^{k-1}-type component of degree k
    aC, g2 = eig_on(M, Cc, -1)     # C: L^{k+1} -> V_k  : eigenvalue a_k
    res[name] = (bW, aC); P(name, ': acts as a scalar on every form-type component:', g1 and g2)
# --- norms of intertwiners (Schur): W^T G W = w_k G_L, C^T G C = c_k G_L
G = C.G_up('u').astype(np.int64); Gd = sp.diags(G, dtype=np.int64, format='csr')
GL = C.pnorm_u.astype(np.int64); GLd = sp.diags(GL, dtype=np.int64, format='csr')
def schur_norm(X, shift):
    Q = (X.T @ Gd @ X).tocsr(); Q.eliminate_zeros()
    offd = (Q - sp.diags(Q.diagonal(), dtype=np.int64)).count_nonzero()
    d = Q.diagonal(); nk = {}; good = (offd == 0)
    for k in range(NAX + 1):
        cols = np.nonzero(ldeg == k)[0]
        r = set((int(d[c]) * int(GL[c])) for c in cols)   # GL = +-1
        if len(r) != 1: good = False
        nk[k + shift] = r.pop()
    return nk, good
wk, gw = schur_norm(W, +1); ck, gc = schur_norm(Cc, -1)
P('Schur norms W^T G W = w_k G_Lambda (k = degree in V):', {k: v for k, v in wk.items() if 0 <= k <= 14}, gw)
P('Schur norms C^T G C = c_k G_Lambda:', {k: v for k, v in ck.items() if 0 <= k <= 14}, gc)
WtC = (W.T @ Gd @ Cc); WtC.eliminate_zeros(); P('W^T G C = 0:', WtC.nnz == 0)
PW = (W @ GLd @ W.T @ Gd).tocsr(); PC = (Cc @ GLd @ Cc.T @ Gd).tocsr()     # = w_k P_W, c_k P_C on degree k
# --- hooks: on degree k,  M = h + (b-h) P_W + (a-h) P_C  exactly
def hook_decomp(M, bW, aC, name):
    h = {}; good = True
    for k in range(0, NAX + 1):
        idx = np.nonzero(vdeg == k)[0]
        Dk = sp.csr_matrix((np.ones(len(idx), dtype=np.int64), (idx, idx)), shape=(DIM, DIM))
        Mk = (M @ Dk).tocsr(); PWk = (PW @ Dk).tocsr(); PCk = (PC @ Dk).tocsr()
        b = bW.get(k); a = aC.get(k)
        w = wk.get(k) if k >= 1 else None; c = ck.get(k) if k <= 13 else None
        dimh = NAX * math.comb(14, k) - (math.comb(14, k + 1) if k < 14 else 0) - (math.comb(14, k - 1) if k > 0 else 0)
        if dimh:
            tr = int(Mk.diagonal().sum())
            hk = (Fr(tr) - (b or 0) * (math.comb(14, k - 1) if k > 0 else 0) - (a or 0) * (math.comb(14, k + 1) if k < 14 else 0)) / dimh
            h[k] = hk
        else:
            hk = Fr(0); h[k] = None
        den = hk.denominator
        D = (Mk * den - Dk * hk.numerator) * ((w or 1) * (c or 1))
        if w is not None: D = D - PWk * int((b - hk) * den * (c or 1))
        if c is not None: D = D - PCk * int((a - hk) * den * (w or 1))
        D = sp.csr_matrix(D); D.eliminate_zeros()
        if D.nnz != 0: good = False
    P(name, ': M = h_k + (b_k-h_k) P_W + (a_k-h_k) P_C on every degree (exact, all of V):', good)
    return h
hN = hook_decomp(N1, *res['N1'], 'N1'); hNp = hook_decomp(N1p, *res['N1p'], 'N1p')
# --- inertia of G on each component, both real forms
def comp_inertia(form):
    Gf = C.G_up(form).astype(np.int64); GLf = (C.pnorm_u if form == 'u' else C.pnorm_gl).astype(np.int64)
    tab = {}
    for k in range(NAX + 1):
        tot = (int(np.count_nonzero(Gf[vdeg == k] > 0)), int(np.count_nonzero(Gf[vdeg == k] < 0)))
        def lam_in(d, s):
            if d < 0 or d > 14 or s is None: return (0, 0)
            p = int(np.count_nonzero(GLf[POP == d] > 0)); n = int(np.count_nonzero(GLf[POP == d] < 0))
            return (p, n) if s > 0 else (n, p)
        # Schur norm signs for this real form: recompute sign relative to u-form (norm ratio is form independent up to the degree phase)
        sw = None if wk.get(k) is None else wk[k]; sc = None if ck.get(k) is None else ck[k]
        if form == 'gl':
            # G_gl = G_u * phase(k), GL_gl(d) = GL_u(d)*phase(d): w_gl = w_u * phase(k)/phase(k-1)
            ph = lambda d: -1 if d % 4 in (0, 3) else 1
            if sw is not None and k >= 1: sw = sw * ph(k) * ph(k - 1)
            if sc is not None and k <= 13: sc = sc * ph(k) * ph(k + 1)
        iw = lam_in(k - 1, sw) if k >= 1 else (0, 0); ic = lam_in(k + 1, sc) if k <= 13 else (0, 0)
        tab[k] = (tot, (tot[0] - iw[0] - ic[0], tot[1] - iw[1] - ic[1]), iw, ic)
    return tab
inU = comp_inertia('u'); inGL = comp_inertia('gl')
# --- table
P('')
P('TABLE S1 (x0 = n_E = 1).  V_k = R^14 (x) L^k = H_k (hook) + [L^{k+1}] + [L^{k-1}].  nu = eigenvalue of N1 (theory II), nu\' of N1\', mu = (2 nu + nu\')/3 of Hess1 (theory I).')
P('  eigenvalue of M_I = n_E x0 (mu - c),  of M_II = n_E x0 (nu - c),  c = 312 - 15/(2 L x0^2).')
P('  k | comp      | mult   | nu(N1)  nu\'(N1p)   mu(Hess1)   3mu/8 | G-inertia u(64,64) | G-inertia gl(128,R)')
spec_I = {}; spec_II = {}
for k in range(NAX + 1):
    dimh = NAX * math.comb(14, k) - (math.comb(14, k + 1) if k < 14 else 0) - (math.comb(14, k - 1) if k > 0 else 0)
    rows = []
    if dimh: rows.append(('H_%d' % k, dimh, hN[k], hNp[k], inU[k][1], inGL[k][1]))
    if k <= 13: rows.append(('L^%d(C)' % (k + 1), math.comb(14, k + 1), res['N1'][1][k], res['N1p'][1][k], inU[k][3], inGL[k][3]))
    if k >= 1: rows.append(('L^%d(W)' % (k - 1), math.comb(14, k - 1), res['N1'][0][k], res['N1p'][0][k], inU[k][2], inGL[k][2]))
    for (nm, mult, nu, nup, iu, igl) in rows:
        mu = (2 * nu + nup) / 3
        spec_I.setdefault(mu, []).append((k, nm, mult)); spec_II.setdefault(nu, []).append((k, nm, mult))
        P(' %2d | %-9s | %6d | %6s  %6s  %9s  %6s | %s | %s' % (k, nm, mult, nu, nup, mu, mu * Fr(3, 8), iu, igl))
P('')
P('distinct eigenvalues of Hess1 (theory I):', len(spec_I));
for mu in sorted(spec_I): P('   mu = %-8s total mult %6d : %s' % (mu, sum(x[2] for x in spec_I[mu]), ', '.join('%s<V_%d' % (x[1], x[0]) for x in spec_I[mu])))
P('distinct eigenvalues of N1 (theory II):', len(spec_II))
for nu in sorted(spec_II): P('   nu = %-8s total mult %6d : %s' % (nu, sum(x[2] for x in spec_II[nu]), ', '.join('%s<V_%d' % (x[1], x[0]) for x in spec_II[nu])))
tot = sum(sum(x[2] for x in v) for v in spec_I.values()); P('sum of multiplicities:', tot, '(dim V = %d)' % DIM)
# --- gauge images [T0, e_J] = 2 e_b^e_J (|J| odd; W-type, lands in V_{|J|+1}) or 2 i_b e_J (|J| even; C-type, V_{|J|-1})
P('')
P('zeroth-order gauge images [T0,eps] (eps = e_J): component and eigenvalues (mu - c for theory I; nu - c for II):')
for d in range(0, 15):
    if d == 0: P('   deg(eps)=0: [T0,1] = 0'); continue
    if d % 2 == 1:
        k = d + 1; nu = res['N1'][0][k]; nup = res['N1p'][0][k]; typ = 'L^%d(W) in V_%d' % (d, k)
    else:
        k = d - 1; nu = res['N1'][1][k]; nup = res['N1p'][1][k]; typ = 'L^%d(C) in V_%d' % (d, k)
    P('   deg(eps)=%2d: %-16s  mu = %-7s nu = %-7s' % (d, typ, (2 * nu + nup) / 3, nu))
# check [T0,e_J] really equals 2W / 2C image
rows = []; cols = []; data = []
for b in range(NAX):
    mL, cL = C.L(b); mR, cR = C.R(b)
    d_ = (cL - cR) * sig[b]      # upper component t^b = g^{bb}[G_b,e_J]
    nz = np.nonzero(d_)[0]; rows.append(b * NM + (nz ^ mL)); cols.append(nz); data.append(d_[nz])
adT = sp.csr_matrix((np.concatenate(data), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, NM), dtype=np.int64)
odd = sp.diags((POP % 2 == 1).astype(np.int64), dtype=np.int64); even = sp.diags(((POP % 2 == 0)).astype(np.int64), dtype=np.int64)
Dg = adT - 2 * (W @ odd) - 2 * (Cc @ even); Dg = sp.csr_matrix(Dg); Dg.eliminate_zeros()
P('   [T0,e_J] = 2 W e_J (|J| odd), 2 C e_J (|J| even): exact on all 16384 J:', Dg.nnz == 0, '; rank of ad(T0) = 16383 (kernel = scalars) [C e_empty = 0 only]')
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s1_sig%s_eps%d.txt' % (sigarg, eps), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
