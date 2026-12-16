"""[float] V6(a): other tempered series, zero base momentum.  Constant-polarisation ansatz of chk/688 (lowest K-type):
F = (unitary character of the remaining diagonal directions) * y^ds * exp(i q (x + i y)),  (x, y) upper-half-plane coordinates of one
SL(2) factor (plane rows i > j).  Then E_a F = (kappa_a + q y w_a) F with w a complex null covector; the equation splits into
  M1(w) z = 0   (y-dependent part)   and   (A s + B(kappa)) z = 0.
Validation: the plain spinor reproduces the chk/688 constants 9/32 (ds=1/4) and 1/32 (ds=3/4).
For the vector-spinor: all solutions on a grid of ds, their exponents, and the Gram matrix of the conserved form z^dag (beta A) z."""
import numpy as np, sys, functools
print = functools.partial(print, flush=True)
from fractions import Fraction as F
from rs import Sys, leg_t
np.set_printoptions(linewidth=200, precision=5, suppress=True)
S = Sys(F(1, 4)); Gh, Gf = 5.25, 3.75; d = S.d; n4 = 4
Vs = [a for a in range(d) if S.labels[a][0] == 'V']; vs = np.array([[float(x) for x in v] for v in S.fr['vs']])
def plane(i, j, eps):
    dv = np.zeros(n4); dv[j] = 1; dv[i] = -1; u = dv / np.linalg.norm(dv)
    w = np.zeros(d, complex); w[S.labels.index(('N', i, j))] = 1j / np.sqrt(2)
    for r, a in enumerate(Vs): w[a] = eps * (vs[r] @ u) / np.sqrt(2)
    return w, vs @ u
def kappa(planes_u, ds, kperp):
    k = np.zeros(d, complex); kV = -S.div[Vs] / 2 + 0j
    for u_, s_ in zip(planes_u, ds): kV = kV - s_ * u_ / np.sqrt(2)
    # real direction orthogonal to all plane directions
    Uv = np.array(planes_u); _, sv, Vh = np.linalg.svd(Uv); perp = Vh[len(planes_u):]
    kV = kV + 1j * kperp * perp[0]
    for r, a in enumerate(Vs): k[a] = kV[r]
    return k
def null(M, tol=1e-8):
    U, sv, Vh = np.linalg.svd(M); r = int((sv > tol * max(1, sv[0])).sum()); return Vh[r:].conj().T
# ---- validation on the plain spinor
def dirac_check():
    gT = S.gup[S.T]
    for ds in (0.25, 0.75, 0.5):
        for eps in (1, -1):
            w, u = plane(1, 0, eps); kp = 0.7
            kap = kappa([u], [ds], kp)
            R = sum(S.gup[a] @ (kap[a] * np.eye(128) + S.Sig[a]) for a in range(d))
            Wn = null(sum(w[a] * S.gup[a] for a in range(d)))
            ev, V = np.linalg.eig(gT @ R)        # s psi = gamma^T R psi
            found = set()
            for s in np.unique(np.round(ev, 7)):
                Es = V[:, abs(ev - s) < 1e-6]
                # intersection of span(Es) with span(Wn)
                sv = np.linalg.svd(np.hstack([Es / np.linalg.norm(Es, axis=0), -Wn]), compute_uv=False)
                m = int((sv < 1e-7).sum())
                if m: om = 1j * (s + S.div[S.T] / 2); found.add((round((om**2).real - kp**2, 6), round(abs((om**2).imag), 6), m))
            print(f"  spinor ds={ds} eps={eps}: (omega^2 - kperp^2, |Im|, multiplicity) =", sorted(found))
print("validation, plain spinor, one plane (expect 0.28125 at ds=0.25 and 0.03125 at ds=0.75, nothing at 0.5):"); dirac_check()
# ---- vector-spinor
A = S.A(); iT = S.idx([S.T]); iS = S.idx(S.sp); Ap = A[np.ix_(iS, iS)]
OmFull = np.kron(np.eye(14), S.beta) @ A
def solve(t, planes, epss, ds, kperp):
    ws, us = [], []
    for (i, j), e in zip(planes, epss):
        w, u = plane(i, j, e); ws.append(w); us.append(u)
    kap = kappa(us, ds, kperp)
    B = S.M(kap, t); Bp = B[np.ix_(iS, iS)]; C = B[np.ix_(iT, iS)]; N = B[np.ix_(iS, iT)]
    AinvN = np.linalg.solve(Ap, N); AinvB = np.linalg.solve(Ap, Bp); W = C @ AinvN
    zT = -np.linalg.solve(W, C @ AinvB); Gen = -(AinvB + AinvN @ zT)
    K = null(C); g = K.conj().T @ Gen @ K
    ev, V = np.linalg.eig(g)
    M1 = np.vstack([S.lin(S.blocksA, w) for w in ws])
    Z = np.zeros((1792, len(ev)), complex); Z[iS] = K @ V; Z[iT] = zT @ Z[iS]; Z = Z / np.linalg.norm(Z, axis=0)
    MZ = M1 @ Z                               # eigenvectors solve (A s + B) z = 0 already; remaining condition M1 z = 0
    res = []
    used = np.zeros(len(ev), bool)
    for idx in range(len(ev)):
        if used[idx]: continue
        cl = abs(ev - ev[idx]) < 1e-6 * (1 + abs(ev[idx])); used |= cl
        s = ev[cl].mean(); Q, R_ = np.linalg.qr(Z[:, cl])
        if Q.shape[1] > 1 and abs(np.diag(R_)).min() < 1e-6: continue_flag = True   # defective cluster: still use the span
        U_, sv, Vh_ = np.linalg.svd(MZ[:, cl] @ np.linalg.pinv(R_), full_matrices=False) if abs(np.diag(R_)).min() > 1e-9 else np.linalg.svd(M1 @ Q, full_matrices=False)
        m = int((sv < 1e-7).sum())
        if m:
            sol = Q @ Vh_[-m:].conj().T
            assert np.linalg.norm((A * s + B) @ sol) < 1e-6 * (1 + abs(s)) and np.linalg.norm(M1 @ sol) < 1e-6
            Gm = sol.conj().T @ OmFull @ sol; Gm = (Gm + Gm.conj().T) / 2; q = np.linalg.eigvalsh(Gm)
            res.append((s, m, int((q > 1e-9).sum()), int((q < -1e-9).sum()), int((abs(q) <= 1e-9).sum())))
    return res
if __name__ == '__main__':
    cases = [("link tau=0.05 (w<0)", leg_t(S, 'link', 0.05, Gh, Gf)), ("uniform c=0.3 (w<0)", leg_t(S, 'uniform', 0.3)), ("S=0 (w>0)", leg_t(S, 'uniform', 0.0)),
             ("link tau=0.02 (w>0)", leg_t(S, 'link', 0.02, Gh, Gf))]
    which = sys.argv[1] if len(sys.argv) > 1 else 'one'
    grid = [j / 4 for j in range(1, 11)] if which == 'one' else None
    if which != 'one': cases = [cases[0], cases[2]]
    for name, t in cases:
        print(f"\n=== {name}; {'one plane (rows 2,1)' if which == 'one' else 'two planes (rows 2,1 and 4,3)'}; columns: ds, eps, kperp | exponent s + div_T/2, multiplicity, form signature (+,-,0) on the solutions")
        tot = [0, 0, 0]
        if which == 'one':
            for ds in grid:
                for eps in (1, -1):
                    for kp in (0.7,):
                        r = solve(t, [(1, 0)], [eps], [ds], kp)
                        for (s, m, p, mi, z0) in r:
                            tot[0] += p; tot[1] += mi; tot[2] += z0
                        if r:
                            print(f"  ds={ds:5.2f} eps={eps:+d} kperp={kp}: " + "; ".join(f"{complex(s + S.div[S.T] / 2):.4f} x{m} ({p},{mi},{z0})" for (s, m, p, mi, z0) in sorted(r, key=lambda x: x[0].imag)))
        else:
            for ds1 in (0.25, 0.75, 1.25, 1.75):
                for ds2 in (0.25, 0.75, 1.25, 1.75):
                    for eps in ((1, 1), (1, -1)):
                        r = solve(t, [(1, 0), (3, 2)], eps, [ds1, ds2], 0.7)
                        for (s, m, p, mi, z0) in r:
                            tot[0] += p; tot[1] += mi; tot[2] += z0
                        if r:
                            print(f"  ds=({ds1},{ds2}) eps={eps} kperp=0.7: " + "; ".join(f"{complex(s + S.div[S.T] / 2):.4f} x{m} ({p},{mi},{z0})" for (s, m, p, mi, z0) in sorted(r, key=lambda x: x[0].imag)))
        print("  TOTAL form signature over all solutions found (+,-,0):", tot)
