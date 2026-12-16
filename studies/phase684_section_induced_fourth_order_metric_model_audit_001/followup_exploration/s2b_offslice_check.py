# s2b: spot-check [exact, sampled] of the phase678 off-slice Ricci data used in s2: R_Y and |G_Y|^2 at a fibre point
# diag(d_i) over the section gamma_0 = delta/(1+K r^2/4)^2 (3-jet at the origin: delta (1 - K r^2/2), cubic part zero).
# Jet helpers (J, jmat_inv, finv, riemann_at_point) are imported from the verify686 script; the assembly is rewritten here
# with the fibre point decoupled from the section value.
import sys, itertools
sys.path.insert(0, '/tmp/claude-1000/s/072839315055/scratchpad/chk/686')
from fractions import Fraction as F
import numpy as np
from c1_total_space import J, jmat_inv, finv, riemann_at_point
def run(K, d, L, lam, sig=(1,1,1,1)):
    eta = [F(s) for s in sig]
    n4 = 4
    # section jets: gamma_ij = eta_ij (1 - K q/2), q = eta(x,x)
    def jet4(c, v, M): return J(F(c), np.array(v, dtype=object), np.array(M, dtype=object))
    Z1 = [F(0)]*4; Z2 = [[F(0)]*4 for _ in range(4)]
    q = jet4(0, Z1, [[eta[i] if i == j else F(0) for j in range(4)] for i in range(4)])
    gam = [[(J.const(eta[i], n4) + q*(-K*eta[i]/2)) if i == j else J.const(0, n4) for j in range(4)] for i in range(4)]
    # d_k gamma_ij = -K eta_ij eta_k x_k  (exact to the order needed: linear, no quadratic term)
    dgam = [[[jet4(0, [(-K*eta[i]*eta[k] if (i == j and m == k) else F(0)) for m in range(4)], Z2) for k in range(4)] for j in range(4)] for i in range(4)]
    g0s = [[eta[i] if i == j else F(0) for j in range(4)] for i in range(4)]
    gaminv = jmat_inv(finv(g0s), gam, n4)
    Gam = [[[None]*4 for _ in range(4)] for _ in range(4)]
    for k in range(4):
        for m in range(4):
            for i in range(4):
                s = J.const(0, n4)
                for l in range(4):
                    s = s + gaminv[k][l]*(dgam[l][m][i] + dgam[l][i][m] - dgam[m][i][l])
                Gam[k][m][i] = s*F(1, 2)
    pairs = [(i, j) for i in range(4) for j in range(i, 4)]; N = 14
    def lift(j4):
        v = np.array([F(0)]*N, dtype=object); M = np.array([[F(0)]*N]*N, dtype=object)
        v[:4] = j4.v; M[:4, :4] = j4.M; return J(j4.c, v, M)
    GamL = [[[lift(Gam[k][m][i]) for i in range(4)] for m in range(4)] for k in range(4)]
    gf = [[d[i]*eta[i] if i == j else F(0) for j in range(4)] for i in range(4)]     # fibre point, decoupled from the section
    g = [[J.const(gf[i][j], N) for j in range(4)] for i in range(4)]
    for a, (i, j) in enumerate(pairs):
        g[i][j] = g[i][j] + J.var(4+a, N)
        if i != j: g[j][i] = g[j][i] + J.var(4+a, N)
    ginv = jmat_inv(finv(gf), g, N)
    T = [[[J.const(0, N) for _ in range(N)] for _ in range(4)] for _ in range(4)]
    for a, (i, j) in enumerate(pairs):
        T[i][j][4+a] = J.const(1, N); T[j][i][4+a] = J.const(1, N)
    for i in range(4):
        for j in range(4):
            for m in range(4):
                s = J.const(0, N)
                for k in range(4):
                    s = s + GamL[k][m][i]*g[k][j] + GamL[k][m][j]*g[i][k]
                T[i][j][m] = -s
    U = [[[sum((ginv[i][j]*T[j][k][A] for j in range(4)), J.const(0, N)) for A in range(N)] for k in range(4)] for i in range(4)]
    tr = [sum((U[i][i][A] for i in range(4)), J.const(0, N)) for A in range(N)]
    Gm = [[None]*N for _ in range(N)]
    for A in range(N):
        for B in range(A, N):
            s = J.const(0, N)
            for i in range(4):
                for k in range(4):
                    s = s + U[i][k][A]*U[k][i][B]
            s = (s - tr[A]*tr[B]*lam)*L
            if A < 4 and B < 4: s = s + g[A][B]
            Gm[A][B] = Gm[B][A] = s
    G0 = np.array([[Gm[A][B].c for B in range(N)] for A in range(N)], dtype=object)
    dG = np.array([[list(Gm[A][B].v) for B in range(N)] for A in range(N)], dtype=object)
    ddG = np.array([[(Gm[A][B].M*F(2)).tolist() for B in range(N)] for A in range(N)], dtype=object)
    RY, RicY, RsY, Ginv = riemann_at_point(G0, dG, ddG)
    Ein = RicY - RsY/2*G0
    nrm = np.einsum('ab,ac,bd,cd->', Ein, Ginv, Ginv, Ein)
    # phase678 formula
    W = F(1)/(4*lam - 1); x = [1/di for di in d]
    hor = [W/(4*L) + 3*K*x[i] - L*K*K*sum((x[i]-x[j])**2 for j in range(4) if j != i) for i in range(4)]
    fib = [-F(5, 4)/L + L*K*K*(x[i]-x[j])**2 for i in range(4) for j in range(i+1, 4)]
    ric = hor + fib + [-F(5, 4)/L]*3 + [W/(4*L)]
    R = sum(ric); D = sum(r*r for r in ric) + F(5, 2)*R*R
    return RsY == R, nrm == D, RsY, nrm
cases = [ (F(1), [F(1)]*4, F(1), F(1,2), (1,1,1,1)),
          (F(2,3), [F(2), F(3), F(5,2), F(7,3)], F(1), F(1,2), (1,1,1,1)),
          (F(-3,5), [F(1,2), F(3), F(5,4), F(2)], F(-3,2), F(1,2), (1,1,1,1)),
          (F(2,3), [F(2), F(3), F(5,2), F(7,3)], F(5,7), F(1,3), (1,1,1,1)),
          (F(4,3), [F(2), F(3,2), F(5,2), F(1,3)], F(-2), F(1,2), (-1,1,1,1)),
          (F(-1,2), [F(3), F(3,2), F(1,2), F(4,3)], F(3,4), F(1,2), (1,-1,-1,-1)) ]
for (K, d, L, lam, sig) in cases:
    a, b, R, D = run(K, d, L, lam, sig)
    print('K0', K, 'd', [str(v) for v in d], 'L', L, 'lam', lam, 'sig', sig, ' R_Y matches:', a, ' |G_Y|^2 matches:', b, flush=True)
