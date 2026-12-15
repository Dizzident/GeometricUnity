#!/usr/bin/env python3
"""VERIFIER 681 item 1: test of F1 on random and structured small pencils s A + K.
I3: all finite exponents s = i w, w real nonzero. I5: semisimple. I4 (full reading of phase667 I4): flux form v^+(iA)v definite on
each eigenspace and sign(w*flux) the same for all exponents.  Claim: I3&I4&I5 <=> Schur complement S definite.
High precision (mpmath, 40 digits) for the spectra; inertia by eigenvalues at the same precision."""
import mpmath as mp, random, sys
mp.mp.dps = 40
random.seed(int(sys.argv[1]) if len(sys.argv) > 1 else 1)
TOL = mp.mpf(10) ** -25
def rnd(): return mp.mpf(random.randint(-9, 9)) / random.randint(1, 4)
def analyse(A, K):
    n = A.rows
    # kernel of A via SVD
    U, sv, V = mp.svd_r(A)
    k = sum(1 for i in range(n) if sv[i] < TOL * sv[0])
    Vh = V.T
    Z = Vh[:, n - k:] if k else None
    if k:
        KZ = Z.T * K * Z
        if abs(mp.det(KZ)) < TOL: return None
        # W = K-orthogonal complement of Z : {x : Z^t K x = 0}
        Um, s2, V2 = mp.svd_r(Z.T * K, full_matrices=True)
        Wb = V2.T[:, k:]
    else:
        Wb = mp.eye(n)
    if abs(mp.det(K)) < TOL: return None
    S = Wb.T * K * Wb; Ap = Wb.T * A * Wb
    S = (S + S.T) / 2
    es = mp.eigsy(S, eigvals_only=True)
    pos = sum(1 for x in es if x > 0); neg = sum(1 for x in es if x < 0)
    M = -mp.inverse(Ap) * S
    ev, ER = mp.eig(M)
    N = M.rows
    imag = all(abs(mp.re(e)) < mp.mpf(10) ** -12 * (1 + abs(e)) for e in ev)
    # semisimple: eigenvector matrix well conditioned
    try: cond = mp.norm(ER, 2) * mp.norm(mp.inverse(ER), 2)
    except ZeroDivisionError: cond = mp.inf
    semis = cond < mp.mpf(10) ** 8
    # flux form on eigenspaces: group eigenvalues
    groups = []
    for i in range(N):
        for g in groups:
            if abs(ev[i] - ev[g[0]]) < mp.mpf(10) ** -10 * (1 + abs(ev[i])): g.append(i); break
        else: groups.append([i])
    signs = set(); defin = True
    if imag and semis:
        for g in groups:
            w = mp.im(ev[g[0]])
            B = mp.matrix(N, len(g))
            for c, i in enumerate(g):
                for r_ in range(N): B[r_, c] = ER[r_, i]
            F = B.H * (mp.mpc(0, 1) * Ap) * B
            F = (F + F.H) / 2
            fe = mp.eighe(F, eigvals_only=True)
            sg = set(1 if x * w > 0 else -1 for x in fe)
            if len(sg) > 1: defin = False
            signs |= sg
    i4 = imag and semis and defin and len(signs) == 1
    return dict(pos=pos, neg=neg, definite=(pos == 0 or neg == 0), imag=imag, semis=semis, i4=i4, signs=signs, defin=defin, N=N, k=k)
def randpencil(n, rk, mode):
    # A = B^t J B, B random (rk x n), rk even
    B = mp.matrix(rk, n)
    for i in range(rk):
        for j in range(n): B[i, j] = rnd()
    J = mp.zeros(rk)
    for i in range(0, rk, 2): J[i, i + 1] = 1; J[i + 1, i] = -1
    A = B.T * J * B
    C = mp.matrix(n, n)
    for i in range(n):
        for j in range(n): C[i, j] = rnd()
    if mode == 'random': K = C + C.T
    elif mode == 'posdef': K = C.T * C + mp.eye(n) / 7
    elif mode == 'negdef': K = -(C.T * C) - mp.eye(n) / 7
    else:
        # Krein-stable mixed: built on W directly: K = congruence of diag(+a_i ..., -b_j ...) adapted to A's canonical pairs, plus kernel part
        # choose basis X (random invertible), A = X^t (J+..+0) X, K = X^t (diag(d) + eps*sym) X
        X = C + 3 * mp.eye(n)
        A0 = mp.zeros(n); D = mp.zeros(n)
        for i in range(0, rk, 2):
            A0[i, i + 1] = 1; A0[i + 1, i] = -1
            d = mp.mpf(random.randint(1, 30)) / 7 * (1 if random.random() < 0.5 else -1)
            D[i, i] = d; D[i + 1, i + 1] = d * (1 if mode == 'krein_iso' else mp.mpf(random.randint(1, 9)) / 5)
        for i in range(rk, n): D[i, i] = rnd() or 1
        if mode == 'krein_pert':
            for i in range(n):
                for j in range(i + 1, n):
                    e = rnd() / 400; D[i, j] += e; D[j, i] += e
        A = X.T * A0 * X; K = X.T * D * X
    return A, K
stats = {}
bad = []
cases = [(4, 4), (5, 4), (6, 4), (6, 6), (7, 4), (8, 6), (9, 6)]
for mode in ('random', 'posdef', 'negdef', 'krein_iso', 'krein', 'krein_pert'):
    for trial in range(60):
        n, rk = random.choice(cases)
        A, K = randpencil(n, rk, mode)
        res = analyse(A, K)
        if res is None: continue
        all3 = res['imag'] and res['semis'] and res['i4']
        key = (mode, 'definite' if res['definite'] else 'mixed', 'imag' if res['imag'] else 'notimag', 'semis' if res['semis'] else 'jordan',
               'I4' if res['i4'] else ('twoSigns' if len(res['signs']) > 1 else 'noI4'))
        stats[key] = stats.get(key, 0) + 1
        if all3 != res['definite']: bad.append((mode, n, rk, res))
for k in sorted(stats): print(k, stats[k])
print('counterexamples to F1 (I3&I4&I5 <=> definite):', len(bad), bad[:3])
# structured: degenerate frequency with indefinite S on the eigenspace
A = mp.matrix([[0, 1, 0, 0], [-1, 0, 0, 0], [0, 0, 0, -1], [0, 0, 1, 0]]); K = mp.diag([1, 1, -1, -1])
print('degenerate example S=diag(1,1,-1,-1), A=J+(-J):', analyse(A, K))
A = mp.matrix([[0, 1, 0, 0], [-1, 0, 0, 0], [0, 0, 0, 1], [0, 0, -1, 0]]); K = mp.diag([1, 1, -2, -2])
print('S=diag(1,1,-2,-2), A=J+J:', analyse(A, K))
