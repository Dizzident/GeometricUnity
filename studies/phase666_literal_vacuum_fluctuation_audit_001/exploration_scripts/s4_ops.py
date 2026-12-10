#!/usr/bin/env python3
"""x667 S4 step 2: the exact operators restricted to V^{so(1,3)} (216 dims) and V^{so(2,3)} (8 dims), L = 1, lambda = 1/5.
For tau in V^{so(1,3)} (Aff(4)-invariant tensor) and a function f of the dilation coordinate (e_I'(f) = f'):
     L(f tau) = n_E [ f' A tau + f (C + x0 (Hess1 - c)) tau ]            (theory I; N1 instead of Hess1 for theory II)
     A = sigma(d tau_coord) = (1/g_I') S~^{I'} ,   C = sum_{m=0..3} (1/g_m) S~^m rho(Lambda(e_m)).
Everything is stored as bilinear forms  B_X = T^t G X T  (integers / rationals).
"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geom
from cl import NAX, NM, DIM, POP, JJ
t0 = time.time()
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
eps = int(sys.argv[1]) if len(sys.argv) > 1 else 1
G = geom.Geom()
dat = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x667/s4_inv.pkl', 'rb'))
T = dat['T'].tocsc(); C23 = dat['C23']; ninv = T.shape[1]
P('=== x667 S4 operators on V^{so(1,3)}: dim', ninv, '; Gram', G.g, '; eps', eps)
C = cl.Cl(G.g, eps)
Nt = C.N_tilde(); Npt = C.Np_tilde()
St = {c: C.S_tilde(c) for c in (0, 1, 2, 3, 13)}
P('operators built (%.1fs)' % (time.time() - t0))
lc = 1
for v in G.g: lc = lc * abs(v) // math.gcd(lc, abs(v))
T0 = np.zeros(DIM, dtype=np.int64)
for a in range(14): T0[a * NM + (1 << a)] = lc // G.g[a]
r = Nt @ T0; exp = np.zeros(DIM, dtype=np.int64)
for a in range(14): exp[a * NM + (1 << a)] = 624 * lc
P('control (non-orthonormal integer frame): N1 T0 = 624 T0 :', np.array_equal(r, exp), '; N1p T0 = 624 T0:', np.array_equal(Npt @ T0, exp))
pn = C.pnorm_u.astype(np.int64)
Dp = sp.diags(np.tile(pn, NAX), dtype=np.int64, format='csr')
Gup = sp.diags(C.G_up('u').astype(np.int64), dtype=np.int64, format='csr')
def obj(M): return np.array(M.toarray() if sp.issparse(M) else M, dtype=object)
Tt = T.T.tocsr()
Gi = obj(Tt @ Gup @ T)
BN = obj(Tt @ Dp @ Nt @ T); BNp = obj(Tt @ Dp @ Npt @ T)
gI = G.g[13]
BA_num = obj(Tt @ Dp @ St[13] @ T)                # B_A = BA_num / gI
Xint = [geom.Geom.int_scaled(G.Lam[m]) for m in range(4)]
BC = np.zeros((ninv, ninv), dtype=object)
for m in range(4):
    rho = geom.rho_sparse(Xint[m][0])
    part = obj(Tt @ Dp @ St[m] @ (rho @ T))
    BC = BC + part * Fr(1, G.g[m] * Xint[m][1])
P('restricted forms built (%.1fs); max |entry|: Gi %d, BN %d, BA %d' % (time.time() - t0, max(abs(x) for x in Gi.flat), max(abs(x) for x in BN.flat), max(abs(x) for x in BA_num.flat)))
BA = BA_num * Fr(1, gI)
sym = lambda M: all(M[i, j] == M[j, i] for i in range(ninv) for j in range(i))
asym = lambda M: all(M[i, j] == -M[j, i] for i in range(ninv) for j in range(i + 1))
P('Gi symmetric:', sym(Gi), '; BN symmetric:', sym(BN), '; BNp symmetric:', sym(BNp), '; BA antisymmetric:', asym(BA))
# alpha from the geometry: box f = (1/g_I)(f'' + alpha f'),  alpha = - g_I sum_a g^{aa} (Lambda(e_a) e_a)^I
alpha = -gI * sum(Fr(1, G.g[a]) * G.Lam[a][13][a] for a in range(14))
P('alpha (volume growth along the dilation coordinate; box f = (f\'\' + alpha f\')/g_I\') =', alpha, ' ; g_I\' =', gI)
D_ = BC - BC.T
P('B_C - B_C^t = alpha * B_A :', all(D_[i, j] == alpha * BA[i, j] for i in range(ninv) for j in range(ninv)), '  => formally self-adjoint with the shift s~ = s + alpha/2')
BCs = BC - BA * (alpha / 2)
P('B_Cs := B_C - (alpha/2) B_A symmetric:', sym(BCs))
# parallel tensors: C tau = 0 on V^{so(2,3)}
Cc = np.array(C23, dtype=object)
Z = BC.dot(Cc)
P('B_C annihilates V^{so(2,3)} (parallel tensors, 8 columns):', all(x == 0 for x in Z.flat))
# inertia of the invariant form
def inertia(M):
    return cl.inertia_q([[Fr(x) for x in row] for row in M])
P('inertia of G on V^{so(1,3)} (u-form):', inertia(Gi))
# labels of the invariant basis vectors
f_, da, db, dc, w = geom.basis_labels(G)
vdeg = cl.vdeg()
deg = []; cls = []
Tc = T.tocsc()
for j in range(ninv):
    rows = Tc[:, j].tocoo().row
    ds = set(vdeg[rows].tolist()); ws = set(w[rows].tolist()); assert len(ds) == 1 and len(ws) == 1
    deg.append(ds.pop()); cls.append(ws.pop())
deg = np.array(deg); cls = np.array(cls)
P('Z2^4 classes present:', sorted(set(cls.tolist())), ' (0 = O(1,3)-invariant; 15 = odd under both T and P)')
# ---- S4a: the eight parallel fluctuations
P(''); P('--- S4a: V^{so(2,3)} (parallel fluctuations; the operator is exactly M)')
G23 = Cc.T.dot(Gi).dot(Cc); N23 = Cc.T.dot(BN).dot(Cc); Np23 = Cc.T.dot(BNp).dot(Cc)
A23 = Cc.T.dot(BA).dot(Cc)
P('  kinetic form <tau_i, A tau_j> on parallel tensors vanishes identically:', all(x == 0 for x in A23.flat))
d23 = []
for j in range(Cc.shape[1]):
    ds = set(deg[i] for i in range(ninv) if Cc[i, j] != 0); assert len(ds) == 1; d23.append(ds.pop())
offd = all(G23[i, j] == 0 and N23[i, j] == 0 and Np23[i, j] == 0 for i in range(8) for j in range(8) if i != j)
P('  G, N1, N1p diagonal in the degree basis:', offd)
P('  degree | G-norm sign | nu (N1) | nu\' (N1p) | mu (Hess1) | Z2^4 class')
mus23 = []
for j in np.argsort(d23):
    nu = Fr(N23[j, j]) / Fr(G23[j, j]); nup = Fr(Np23[j, j]) / Fr(G23[j, j]); mu = (2 * nu + nup) / 3
    jj = [i for i in range(ninv) if Cc[i, j] != 0][0]
    mus23.append((d23[j], mu, nu))
    P('   %2d | %s | %s | %s | %s | %d' % (d23[j], '+' if G23[j, j] > 0 else '-', nu, nup, mu, cls[jj]))
pickle.dump(dict(Gi=Gi, BN=BN, BNp=BNp, BA=BA, BC=BC, BCs=BCs, alpha=alpha, gI=gI, deg=deg, cls=cls, C23=Cc, mus23=mus23),
            open('/tmp/claude-1000/s/072839315055/scratchpad/x667/s4_ops_eps%d.pkl' % eps, 'wb'))
open('/tmp/claude-1000/s/072839315055/scratchpad/x667/out_s4_ops_eps%d.txt' % eps, 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
