# corejet.py - same Euler-Lagrange tensor as core.py but assembled from the 2-jet (g, dg, ddg) at one point by product rules.
# Works for exact numbers or symbols.  jet: g (n x n), A[c] = d_c g, Hs[c][d] = d_c d_d g.
import sympy as sp
def EL_jet(g, A, Hs, Lv, lv, simp=sp.cancel):
    n = g.shape[0]
    ap = lambda M: M.applyfunc(simp)
    gi = ap(g.inv())
    dgi = [ap(-gi*A[c]*gi) for c in range(n)]
    M = [ap(gi*A[a]) for a in range(n)]
    dM = [[ap(dgi[c]*A[a] + gi*Hs[c][a]) for c in range(n)] for a in range(n)]      # dM[a][c] = d_c M_a
    tr = lambda X: simp(X.trace())
    gam = sp.zeros(n, n); dgam = [sp.zeros(n, n) for c in range(n)]
    for a in range(n):
        for b in range(n):
            gam[a, b] = simp(g[a, b] + Lv*(tr(M[a]*M[b]) - lv*tr(M[a])*tr(M[b])))
            for c in range(n):
                dgam[c][a, b] = simp(A[c][a, b] + Lv*(tr(dM[a][c]*M[b]) + tr(M[a]*dM[b][c])
                                     - lv*(tr(dM[a][c])*tr(M[b]) + tr(M[a])*tr(dM[b][c]))))
    W = ap(gam.inv())
    dW = [ap(-W*dgam[c]*W) for c in range(n)]
    dlog = [simp(sum(W[a, b]*dgam[c][a, b] for a in range(n) for b in range(n))/2) for c in range(n)]
    P = W/2
    for a in range(n):
        for b in range(n):
            P += (Lv/2)*W[a, b]*(-M[a]*M[b]*gi - M[b]*M[a]*gi + lv*(tr(M[b])*M[a]*gi + tr(M[a])*M[b]*gi))
    E = P
    for c in range(n):
        Pi = sp.zeros(n, n); dPi = sp.zeros(n, n)
        for b in range(n):
            T = M[b]*gi - lv*tr(M[b])*gi
            dT = dM[b][c]*gi + M[b]*dgi[c] - lv*(tr(dM[b][c])*gi + tr(M[b])*dgi[c])
            Pi += Lv*W[c, b]*T
            dPi += Lv*(dW[c][c, b]*T + W[c, b]*dT)
        E = E - dPi - Pi*dlog[c]
    return ap(E), gam
def jet_of(gexpr, X, point):
    n = len(X)
    A = [gexpr.diff(x) for x in X]
    Hs = [[A[c].diff(X[d]) for d in range(n)] for c in range(n)]
    s = lambda Mx: Mx.subs(point)
    return s(gexpr), [s(a) for a in A], [[s(h) for h in row] for row in Hs]
