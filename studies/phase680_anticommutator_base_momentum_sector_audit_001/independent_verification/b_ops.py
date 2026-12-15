#!/usr/bin/env python3
"""VERIFIER b_ops: exact integer forms of the reduced operator on V^stab for the family (1 + rT*Top/48) E3A,
Top = top monomial of THIS frame.  gl-type pairing.  Each form X is stored as two integer matrices (X0, XOm) with
  X(rT) = X0/den0 + rT * XOm/denOm .
usage: b_ops.py side"""
import sys, time, math, pickle
from fractions import Fraction as Fr
import numpy as np, scipy.sparse as sp
import cl, geo
from cl import NAX, NM, DIM
t0 = time.time()
side = sys.argv[1]
W = '/tmp/claude-1000/s/072839315055/scratchpad/chk/680/'
G = geo.Geom(side); g = G.g
C = cl.Cl(g, 1)
print('side', side, 'Gram', g)
dat = pickle.load(open(W + 'inv_%s.pkl' % side, 'rb'))
T = dat['T'].tocsc(); deg = dat['deg']; w = dat['w']; C13 = dat['C13']; n = T.shape[1]
Tt = T.T.tocsr()
pn = C.pnorm_gl.astype(np.int64)
Dp = sp.diags(np.tile(pn, NAX), dtype=np.int64, format='csr')
Gup = sp.diags(C.G_up('gl').astype(np.int64), dtype=np.int64, format='csr')
# Omega = G_0...G_13 as left and right multiplication
LOm = C.comp(*[C.L(a) for a in range(14)])
ROm = C.comp(*[C.R(a) for a in reversed(range(14))])
m2, c2 = C.comp(LOm, LOm)
assert m2 == 0 and len(set(c2.tolist())) == 1
Om2 = int(c2[0]); rt = math.isqrt(Om2); assert rt * rt == Om2
print('Top^2 =', Om2, ' Top^ = Top/%d' % rt)
# anticommutes with generators
for a in range(14):
    m_, c_ = C.comp(LOm, C.L(a)); m__, c__ = C.comp(C.L(a), LOm)
    assert (c_ == -c__).all()

def St0(c, j, b):
    return C.St(c, j, b)
def StOm(c, j, b):
    m1, c1 = C.comp(LOm, C.L(j), C.L(c), C.L(b)); m2_, c2_ = C.comp(C.R(b), C.R(c), C.R(j), ROm)
    assert m1 == m2_
    return (m1, -(c1 + c2_))
def S_tilde(fn, c):
    return C.assemble(lambda j, b: fn(c, j, b), [(j, b) for j in range(NAX) for b in range(NAX) if len({j, b, c}) == 3])
axes = (0, 1, 2, 3, 6, 8, 9, 12, 13)
ST = {0: {c: S_tilde(St0, c) for c in axes}, 1: {c: S_tilde(StOm, c) for c in axes}}
print('symbol tables built %.1fs' % (time.time() - t0)); sys.stdout.flush()

def safe_form(X, TT):
    Y = X @ TT; Z = Dp @ Y; B = Tt @ Z
    Ya = abs(X).astype(np.float64) @ abs(TT).astype(np.float64); Ba = abs(Tt).astype(np.float64) @ Ya
    mx = Ba.max() if Ba.nnz else 0.0
    assert mx < 2.0 ** 62, 'overflow risk %.3g' % mx
    return np.asarray(B.toarray(), dtype=np.int64)
def smul(M, f):
    f = int(f); mx = int(np.abs(M).max()) if M.size else 0
    assert mx * abs(f) < 2 ** 62
    return M * np.int64(f)
def sigma_form(cov, part, TT=None):
    terms = [(c, Fr(cov[c]) / g[c]) for c in range(14) if cov[c] != 0]
    D = 1
    for c, f in terms: D = D * f.denominator // math.gcd(D, f.denominator)
    M = None
    for c, f in terms:
        p_ = ST[part][c] * int(f * D); M = p_ if M is None else M + p_
    return safe_form(M.tocsr(), T if TT is None else TT), D

Gi = np.asarray((Tt @ Gup @ T).toarray(), dtype=np.int64)
res = dict(side=side, g=g, deg=deg, w=w, C13=C13, Gi=Gi, rt=rt)
th3 = [Fr(0)] * 14; th3[3] = Fr(1)
Lam = [(geo.rho_sparse(Ai), D) for Ai, D in (geo.int_scaled(G.Lam[m]) for m in range(4))]
Kk = [(geo.rho_sparse(Ai), D) for Ai, D in (geo.int_scaled(A) for A in G.K)]
for part in (0, 1):
    A, dA = sigma_form(G.nu, part); AI, dAI = sigma_form(G.tr, part); B, dB = sigma_form(th3, part)
    lc = 1
    for m in range(4):
        d_ = abs(g[m]) * Lam[m][1]; lc = lc * d_ // math.gcd(lc, d_)
    BC = np.zeros((n, n), dtype=np.int64)
    for m in range(4):
        M, D = Lam[m]
        BC = BC + smul(safe_form(ST[part][m], (M @ T).tocsc()), lc // (g[m] * D))
    lk = 1
    for (ax, kk) in ((6, 2), (8, 4), (9, 5)):
        d_ = 2 * abs(g[ax]) * Kk[kk][1]; lk = lk * d_ // math.gcd(lk, d_)
    BCK = np.zeros((n, n), dtype=np.int64)
    for (ax, kk) in ((6, 2), (8, 4), (9, 5)):
        M, D = Kk[kk]
        BCK = BCK + smul(safe_form(ST[part][ax], (M @ T).tocsc()), lk // (2 * g[ax] * D))
    res[part] = dict(A=A, dA=dA, AI=AI, dAI=dAI, B=B, dB=dB, C=BC, dC=lc, CK=BCK, dCK=lk)
    print('part', part, 'den', dA, dAI, dB, lc, lk, 'max', [int(abs(x).max()) for x in (A, AI, B, BC, BCK)], '%.1fs' % (time.time() - t0)); sys.stdout.flush()
print('nu', [str(x) for x in G.nu], 'tr', [str(x) for x in G.tr])
pickle.dump(res, open(W + 'ops_%s.pkl' % side, 'wb'))
print('done %.1fs' % (time.time() - t0))
