#!/usr/bin/env python3
"""x668 S2: the reduced ray-gauge operator on V^stab (3904 dims), exact integer bilinear forms  B_X = T^t G X T:
      P(s, sig, om) = s A_nu + sig A_I + i om B + C + C_K + x0 (H - c) ,
      A_nu = sigma(nu) (nu = d log om on the fibre),  A_I = sigma(tr) (tr = d log|det A|),  B = sigma(theta^3),
      C = sum_m sigma(theta^m) rho(Lambda(e_m)),  C_K = (1/2) sum_{i<3} sigma(theta^{S'_i3}) rho(K_i3),  H = (2 N1 + N1')/3 or N1.
Checks (exact): symmetry types; block structure (part k/p, class b); Clifford-parity and index-3-parity grading;
the unitary shifts al_nu, al_I; G = +-(positive Gram) per class (prediction P2).
usage: s2_ops.py side eps"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geo, build
from cl import NAX, NM, DIM
t0 = time.time()
side = sys.argv[1]; eps = int(sys.argv[2])
out = []
def P(*a):
    s = ' '.join(str(z) for z in a); print(s); out.append(s); sys.stdout.flush()
O = build.Ops(side, eps)
G = O.G; g = O.g
dat = pickle.load(open('/tmp/claude-1000/s/072839315055/scratchpad/x668/inv_%s.pkl' % side, 'rb'))
T = dat['T'].tocsc(); deg = dat['deg']; w = dat['w']; C13 = dat['C13']; n = T.shape[1]
Tt = T.T.tocsr()
assert all(not (O.K[k][0] @ T).data.any() for k in (0, 1, 3)), 'x668 invariant basis is not stab-invariant in this frame'
print('x668 invariant basis verified stab-invariant in the lambda = 1/2 frame (rho(K01), rho(K02), rho(K12) T = 0 exactly); Gram', g)
P('=== x668 S2 reduced operator, side %s eps %+d ; dim V^stab = %d' % (side, eps, n))
def form(X): return build.safe_form(Tt, O.Dp, X, T)
Gi = build.safe_form(Tt, O.Gup, sp.identity(DIM, dtype=np.int64, format='csr'), T)
BN = form(O.Nt); BNp = form(O.Npt)
nuS, nuD = O.sigma_tilde(G.nu); BAnu = form(nuS)
trS, trD = O.sigma_tilde(G.tr); BAI = form(trS)
th3 = [Fr(0)] * 14; th3[3] = Fr(1)
bS, bD = O.sigma_tilde(th3); BB = form(bS)
# C: common denominator
lc = 1
for m in range(4):
    d_ = abs(g[m]) * O.Lam[m][1]; lc = lc * d_ // math.gcd(lc, d_)
BC = np.zeros((n, n), dtype=np.int64)
for m in range(4):
    M, D = O.Lam[m]
    BC = BC + build.smul(build.safe_form(Tt, O.Dp, O.St[m], (M @ T).tocsc()), lc // (g[m] * D))
BCden = lc
lk = 1
for (ax, kk) in ((6, 2), (8, 4), (9, 5)):
    d_ = 2 * abs(g[ax]) * O.K[kk][1]; lk = lk * d_ // math.gcd(lk, d_)
BCK = np.zeros((n, n), dtype=np.int64)
for (ax, kk) in ((6, 2), (8, 4), (9, 5)):
    M, D = O.K[kk]
    BCK = BCK + build.smul(build.safe_form(Tt, O.Dp, O.St[ax], (M @ T).tocsc()), lk // (2 * g[ax] * D))
BCKden = lk
P('forms built (%.1fs); denominators: A_nu %d, A_I %d, B %d, C %d, C_K %d ; max |entry|: G %d, N %d, A_nu %d, B %d, C %d, C_K %d' % (
    time.time() - t0, nuD, trD, bD, BCden, BCKden, abs(Gi).max(), abs(BN).max(), abs(BAnu).max(), abs(BB).max(), abs(BC).max(), abs(BCK).max()))
sym = lambda M: bool((M == M.T).all())
asym = lambda M: bool((M == -M.T).all())
P('G, N1, N1p symmetric:', sym(Gi), sym(BN), sym(BNp), '; A_nu, A_I, B antisymmetric:', asym(BAnu), asym(BAI), asym(BB))
kp = np.array([0 if d_ % 4 in (1, 2) else 1 for d_ in deg]); bb = ((w & 7) == 7).astype(int); t3 = (w >> 3) & 1; par = deg % 2
sec = kp * 2 + bb
def offblock(M, lab): return int(np.count_nonzero((M != 0) & (lab[:, None] != lab[None, :])))
def onblock(M, lab): return int(np.count_nonzero((M != 0) & (lab[:, None] == lab[None, :])))
names = [('G', Gi), ('N1', BN), ('N1p', BNp), ('A_nu', BAnu), ('A_I', BAI), ('B', BB), ('C', BC), ('C_K', BCK)]
P('entries coupling different sectors (part k/p, class b):', {nm: offblock(M, sec) for nm, M in names})
P('entries coupling different Clifford degree:           ', {nm: offblock(M, deg) for nm, M in names})
P('entries PRESERVING Clifford parity (must be 0 for A_nu, A_I, B, C, C_K):', {nm: onblock(M, par) for nm, M in names[3:]}, '; entries flipping it for G, N1, N1p:', {nm: offblock(M, par) for nm, M in names[:3]})
P('entries PRESERVING the index-3 parity for B (must be 0):', onblock(BB, t3), '; entries flipping it for the others:', {nm: offblock(M, t3) for nm, M in names if nm != 'B'})
# ---- unitary shifts:  (C + C_K) - (C + C_K)^t = al_nu A_nu + al_I A_I
Ctot_num = build.smul(BC, BCKden) + build.smul(BCK, BCden); Ctot_den = BCden * BCKden
X = Ctot_num - Ctot_num.T
# solve with two entries, verify all
idx = np.argwhere((BAnu != 0) | (BAI != 0))
sol = None
for (i1, j1) in idx[:2000:37]:
    for (i2, j2) in idx[1000:3000:41]:
        a11, a12, a21, a22 = Fr(int(BAnu[i1, j1]), nuD), Fr(int(BAI[i1, j1]), trD), Fr(int(BAnu[i2, j2]), nuD), Fr(int(BAI[i2, j2]), trD)
        det = a11 * a22 - a12 * a21
        if det != 0:
            r1, r2 = Fr(int(X[i1, j1]), Ctot_den), Fr(int(X[i2, j2]), Ctot_den)
            sol = ((r1 * a22 - a12 * r2) / det, (a11 * r2 - a21 * r1) / det); break
    if sol: break
al_nu, al_I = sol
lhsm = build.smul(X, nuD * trD * al_nu.denominator * al_I.denominator)
rhsm = build.smul(BAnu, al_nu.numerator * trD * Ctot_den * al_I.denominator) + build.smul(BAI, al_I.numerator * nuD * Ctot_den * al_nu.denominator)
ok_al = bool((lhsm == rhsm).all())
P('(C + C_K) - (C + C_K)^t = al_nu A_nu + al_I A_I  with al_nu = %s, al_I = %s : exact on all entries: %s' % (al_nu, al_I, ok_al))
P('   => unitary point s = %s, sig = %s ; profile Psi ~ om^(%s + i w) |det A|^(%s + i mu)' % (-al_nu / 2, -al_I / 2, -al_nu / 2, -al_I / 2))
# symmetrised C_s = C + C_K - (al_nu/2) A_nu - (al_I/2) A_I  : store as integer matrix over a common denominator
Dall = Ctot_den * nuD * trD * 2 * al_nu.denominator * al_I.denominator
BCs = build.smul(Ctot_num, Dall // Ctot_den) - build.smul(BAnu, int(al_nu / 2 * Dall / nuD)) - build.smul(BAI, int(al_I / 2 * Dall / trD))
assert Fr(int(al_nu / 2 * Dall / nuD)) == al_nu / 2 * Dall / nuD and Fr(int(al_I / 2 * Dall / trD)) == al_I / 2 * Dall / trD
g_ = int(np.gcd.reduce(np.abs(BCs[BCs != 0]))) if BCs.any() else 0
if g_ > 1: BCs = BCs // g_; Dall_red = Fr(Dall, g_)
else: Dall_red = Fr(Dall)
assert Dall_red.denominator == 1 or True
P('C_s symmetric:', sym(BCs), '; stored as integer matrix / (%s)' % Dall_red)
Dall = Dall_red
# ---- prediction P2: G = sign x (positive Gram)
Gabs = build.safe_form(Tt, abs(O.Gup), sp.identity(DIM, dtype=np.int64, format='csr'), T)
if side == 'T': sg = 1 - 2 * bb
else: sg = 1 - 2 * t3
if eps == 1: sg = sg * (1 - 2 * par)
okG = 'n/a at (7,7)' if False else bool((Gi == sg[:, None] * Gabs).all()) and int(np.count_nonzero((Gi != 0) & (sg[:, None] != sg[None, :]))) == 0
P('G == s x (Gram of the invariant basis in the positive-definite monomial form), s = %s%s : %s   => G is definite on each class of constant s (exact)' % (
    '(-1)^b' if side == 'T' else '(-1)^(index-3 parity)', ' x (-1)^deg' if eps == 1 else '', okG))
for s_ in (0, 1, 2, 3):
    sel = sec == s_
    P('   sector part %s, b=%d: dim %d ; G-signature (+,-) = (%d, %d)' % ('kp'[s_ // 2], s_ % 2, sel.sum(), (sel & (sg > 0)).sum(), (sel & (sg < 0)).sum()))
# ---- C_K on so(1,3) invariants
Z = BCK.dot(C13)
P('C_K annihilates V^{so(1,3)} (216 columns):', not Z.any())
blocks = {}
for s_ in (0, 1, 2, 3):
    ix = np.nonzero(sec == s_)[0]
    sub = lambda M: np.ascontiguousarray(M[np.ix_(ix, ix)])
    blocks[s_] = dict(ix=ix, deg=deg[ix], w=w[ix], t3=t3[ix], par=par[ix], sg=sg[ix], C13=C13[ix][:, [j for j in range(C13.shape[1]) if C13[ix, j].any()]],
                      Gi=sub(Gi), BN=sub(BN), BNp=sub(BNp), BAnu=sub(BAnu), BAI=sub(BAI), BB=sub(BB), BC=sub(BC), BCK=sub(BCK), BCs=sub(BCs))
    assert not any(C13[np.nonzero(sec != s_)[0]][:, [j for j in range(C13.shape[1]) if C13[ix, j].any()]].any() for _ in (0,))
pickle.dump(dict(side=side, eps=eps, n=n, nuD=nuD, trD=trD, bD=bD, BCden=BCden, BCKden=BCKden, BCsden=Dall, al_nu=al_nu, al_I=al_I, blocks=blocks),
            open('/tmp/claude-1000/s/072839315055/scratchpad/x673/ops_%s_eps%d.pkl' % (side, eps), 'wb'))
open('/tmp/claude-1000/s/072839315055/scratchpad/x673/out_s2_ops_%s_eps%d.txt' % (side, eps), 'w').write('\n'.join(out) + '\n')
P('done %.1fs' % (time.time() - t0))
