"""Mechanism for (C): chirality-charge grading. Q_sigma X = (sigma/2)(Omega X - X Omega) on the real form."""
import random, numpy as np
from fractions import Fraction as Fr
from model import *
import la
random.seed(655003)

def Qalg(sigma):
    Q = np.zeros((16, 16), dtype=object)
    for I in masks:
        X = sigma * (OM @ Fb[I] - Fb[I] @ OM)   # = 2 * Q f_I
        c = coords(X)
        for J in masks: Q[J, I] = Fr(c[J], 2)
    return Q

def projectors(sigma):
    Q = Qalg(sigma); I = la.frmat(np.eye(16, dtype=int))
    Pp = (Q @ Q + Q) / 2; Pm = (Q @ Q - Q) / 2; P0 = I - Q @ Q
    assert ((Q @ Q @ Q) == Q).all()
    return Q, {1: Pp, 0: P0, -1: Pm}

def kron(n, P):
    M = np.zeros((16 * n, 16 * n), dtype=object); M[...] = Fr(0)
    for a in range(n): M[a * 16:(a + 1) * 16, a * 16:(a + 1) * 16] = P
    return M

HALF = [k for k in range(NOPS) if '[G' in NAMES[k]]   # plain outer soldering element: 10 operators
assert len(HALF) == 10

if __name__ == '__main__':
    for sigma in (1, -1):
        Q, PR = projectors(sigma)
        print(f'\n=== sigma={sigma}: dims of charge sectors of the real form: ', {q: la.rank(PR[q]) for q in PR})
        # Q is a derivation of the bracket, and antisymmetric for the pairing
        der = True
        ccf = cc
        for I in masks:
            for J in masks:
                lhs = Q @ la.frmat(cc[I, J]); rhs = sum(Q[K, I] * cc[K, J] for K in masks) + sum(Q[K, J] * cc[I, K] for K in masks)
                der &= all(lhs[k] == rhs[k] for k in masks)
        gd = np.diag(la.frmat(galg_d))
        print('   Q derivation of the Lie bracket:', der, '; pairing charge-neutral (gQ + Q^T g = 0):', ((gd @ Q + Q.T @ gd) == 0).all())
        # curvature symbols have charge 0; theta(1 -/+ Omega) charges
        Q96 = kron(6, Q); Q64 = kron(4, Q)
        print('   linearised curvature F(h) has charge 0:', all(((Q96 @ CV[mn]) == 0).all() for mn in CV), '; F_K charge 0:', ((Q96 @ FK) == 0).all())
        for s in (1, -1):
            T0 = la.frmat(THETA) + s * la.frmat(OTHETA)     # (1 + s Omega) theta
            QT = Q64 @ T0
            ch = [q for q in (1, 0, -1) if (QT == q * T0).all()]
            print(f'   background (1{s:+d} Omega).theta has charge', ch if ch else 'MIXED')
        # LEMMA: every projected base operator O_k + sigma O_partner(k) has charge +1 w.r.t. Q_sigma:
        #   <S, O F> = 0 unless q(S) + q(F) + 1 = 0
        P64 = {q: kron(4, PR[q]) for q in PR}; P96 = {q: kron(6, PR[q]) for q in PR}
        ok = True; nonzero_blocks = set()
        for k in HALF:
            Wp = la.frmat(W[k]) + sigma * la.frmat(W[partner(k)])
            for q1 in PR:
                for q2 in PR:
                    blk = P64[q1].T @ Wp @ P96[q2]
                    nz = (blk != 0).any()
                    if nz: nonzero_blocks.add((q1, q2))
                    if nz and q1 + q2 != -1: ok = False
        print('   LEMMA projected base ops have charge +1 (all 10):', ok, ' nonzero (q_S,q_F) blocks:', sorted(nonzero_blocks))
        # non-projected: the plain op alone is not homogeneous
        Wp = la.frmat(W[HALF[0]])
        print('   (control) unprojected first[G;C] nonzero blocks:', sorted((q1, q2) for q1 in PR for q2 in PR if (P64[q1].T @ Wp @ P96[q2] != 0).any()))
