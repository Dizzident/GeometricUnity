import sys, numpy as np, scipy.linalg as sla
import sl
S = sl.Sec2('T', -1, 2, 2); sg = int(S.sg[0]); E = sg * S.G.astype(float); n = S.n
# G is block diagonal by degree: orthonormalise degree by degree so that the basis keeps pure degree
H = np.zeros((n, n)); Lfull = np.zeros((n, n))
for d in sorted(set(S.deg.tolist())):
    ix = np.nonzero(S.deg == d)[0]; L = np.linalg.cholesky(E[np.ix_(ix, ix)]); Lfull[np.ix_(ix, ix)] = sla.solve_triangular(L, np.eye(len(ix)), lower=True)
H = Lfull @ (S.Hn / 3.0) @ Lfull.T * sg; C = Lfull @ (S.Csn / float(S.Csd)) @ Lfull.T * sg
rho = 0.0226715; x0 = rho ** 0.5; c = 312 + 7.5 / rho
K = C + x0 * (H - c * np.eye(n)); w, U = np.linalg.eigh(K); i = np.argmin(np.abs(w)); v = U[:, i]
print('norm of v by degree:', {int(d): float('%.3e' % np.linalg.norm(v[S.deg == d])) for d in sorted(set(S.deg.tolist()))})
print('index-3 classes in v:', {int(t): float('%.3e' % np.linalg.norm(v[S.t3 == t])) for t in (0, 1)})
I12 = np.nonzero(S.deg == 12)[0]; I11 = np.nonzero(S.deg == 11)[0]; I8 = np.nonzero(S.deg == 8)[0]
for nm, I in (('12', I12), ('11', I11)):
    Hd = H[np.ix_(I, I)]; ev, W_ = np.linalg.eigh(Hd); vals = sorted(set(np.round(ev, 6)))
    print(' degree %s: H eigenvalues %s ; weight of v: %s' % (nm, vals, {float(m): float('%.3e' % np.linalg.norm(W_[:, np.abs(ev - m) < 1e-5].T @ v[I])) for m in vals}))
# largest subspace of V_12 + V_11 invariant under C and H (float): iterate X -> {x in X : Cx in X, Hx in X}
J = np.concatenate([I12, I11]); Q = np.zeros((n, len(J))); Q[J, np.arange(len(J))] = 1.0
for it in range(40):
    Pout = lambda Y: Y - Q @ (Q.T @ Y)
    M = np.vstack([Pout(C @ Q), Pout(H @ Q)])
    u, s, vt = np.linalg.svd(M, full_matrices=True); r = int((s > 1e-8 * max(s[0], 1)).sum()) if len(s) else 0
    if r == 0: break
    Q = Q @ vt[r:].T
    if Q.shape[1] == 0: break
print('largest subspace of V_12 + V_11 invariant under C_s and H: dim', Q.shape[1], ' (degree-12 part rank %d, degree-11 part rank %d)' % (np.linalg.matrix_rank(Q[I12], tol=1e-8), np.linalg.matrix_rank(Q[I11], tol=1e-8)), ' ; v inside it (residual):', float(np.linalg.norm(v - Q @ (Q.T @ v))))
np.save('invQ_sec2.npy', Q)
if Q.shape[1]:
    Kr = Q.T @ K @ Q; print('   smallest |eigenvalue| of K0 on it at rho=%.7f: %.3e' % (rho, np.abs(np.linalg.eigvalsh(Kr)).min()))
