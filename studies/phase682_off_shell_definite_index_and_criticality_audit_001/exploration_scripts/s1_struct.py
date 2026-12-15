#!/usr/bin/env python3
"""x682 structure probes (FLOAT, rank decisions by SVD gaps): degree support of the forms per block; common K-orthogonal complement of Z;
T-independent parts.  usage: s1_struct.py r"""
import sys, numpy as np, lib682
r = float(sys.argv[1]); F = lib682.Fam(r, equil=True); degW = F.deg[F.piv]
for b in range(4):
    B = F.B[b]; dg = F.deg[B['ix']]; ds = sorted(set(dg)); print('\nblock %d n %d rank %d: degrees %s' % (b, B['n'], B['rk'], {int(d): int((dg == d).sum()) for d in ds}))
    def supp(M): return sorted({(int(d1), int(d2)) for d1 in ds for d2 in ds if d1 <= d2 and np.abs(M[np.ix_(dg == d1, dg == d2)]).max() > 1e-9})
    print('  P couples degree pairs', supp(B['P'])); print('  R = sym P D couples', supp(B['R'])); print('  PA couples', supp(B['A']))
    for dm in sorted(set(degW)):
        M = np.abs(B['Th'][degW == dm]).sum(0); print('  Theta_m with deg m = %d (%d of them) couple' % (dm, (degW == dm).sum()), supp(M))
    Z = B['Z']; zdeg = {int(d): float(np.linalg.norm(Z[dg == d])) for d in ds}; print('  kernel Z: dim %d, Frobenius weight per degree %s' % (Z.shape[1], {k: round(v, 3) for k, v in zdeg.items()}))
    for d in ds:
        s = np.linalg.svd(B['A'][np.ix_(dg == d, dg == d)], compute_uv=False) if False else None
    # common K-orthogonal complement of Z: X = {x : z^t M x = 0 for all z in Z, all M in {R, P, Theta_m}}
    fam = [B['R'], B['P']] + [B['Th'][m] for m in range(59)]
    C = np.vstack([Z.T @ M for M in fam]); sv = np.linalg.svd(C, compute_uv=False); rk = int((sv > 1e-9 * sv[0]).sum())
    print('  common K-orthogonal complement X of Z over the whole family: dim %d (constraint rank %d of %d; sv gap %.1e | %.1e)' % (B['n'] - rk, rk, B['n'], sv[rk - 1] / sv[0], (sv[rk] / sv[0]) if rk < len(sv) else 0))
    # same for the T-dependent part only (kappa, constant excluded): vectors x with Theta_m x = 0 for all m  (K0 x independent of T)
    C2 = np.vstack([B['Th'][m] for m in range(59)]); sv = np.linalg.svd(C2, compute_uv=False); rk2 = int((sv > 1e-9 * sv[0]).sum())
    print('  common kernel of all Theta_m: dim %d' % (B['n'] - rk2))
    # span of the family as a space of forms; T-independent sub-block: subspace U with u^t Theta_m u' = 0 for all m is quadratic; report linear proxy:
    tot = sum(np.abs(M) for M in fam[2:]); zero_rows = int((tot.sum(1) < 1e-9).sum()); print('  coordinates untouched by every Theta_m: %d ; zero diagonal-degree blocks of sum|Theta|: %s' % (zero_rows, [int(d) for d in ds if np.abs(tot[np.ix_(dg == d, dg == d)]).max() < 1e-9]))
