"""x674 library: real Cl(7,7) matrices in an orthonormal frame, the frozen fermionic operator of eq. 9.16 (reading R-A),
exact integer construction; modular linear algebra helpers.
Axis order (phase671 frame, normalised): e0..e3, S01,S02,S03, S12,S13,S23, D0,D1,D2, I
eta = (+,-,-,-, -,-,-, +,+,+, +,+,+, -);  "5" = axes 0,1,2,3,13 (signature (1,4)); "9" = axes 4..12 (signature (6,3))."""
import os
import numpy as np
CS = int(os.environ.get("X674_CS", "1"))     # Clifford sign: {gamma_a,gamma_b} = 2*CS*eta_ab (default +1)

ETA = [1, -1, -1, -1, -1, -1, -1, 1, 1, 1, 1, 1, 1, -1]
FIVE = [0, 1, 2, 3, 13]
NINE = list(range(4, 13))
TAU = [21 if a in FIVE else 15 for a in range(14)]     # -4 c_a ; T(e^_a) = (tau_a/(4 kappa)) (1+s Om) gamma_a
NS = 128
NZ = 14 * NS
NV = 15 * NS


def gammas():
    s1 = np.array([[0, 1], [1, 0]], dtype=np.int64)
    e2 = np.array([[0, 1], [-1, 0]], dtype=np.int64)
    s3 = np.array([[1, 0], [0, -1]], dtype=np.int64)
    I2 = np.eye(2, dtype=np.int64)
    pos, neg = [], []
    for k in range(7):
        for mat, bucket in ((s1, pos), (e2, neg)):
            f = [s3] * k + [mat] + [I2] * (7 - k - 1)
            M = f[0]
            for x in f[1:]:
                M = np.kron(M, x)
            bucket.append(M)
    G = []
    ip = 0; im = 0
    for a in range(14):
        if ETA[a] * CS == 1:
            G.append(pos[ip]); ip += 1
        else:
            G.append(neg[im]); im += 1
    return G


G = gammas()
I128 = np.eye(NS, dtype=np.int64)
OM = I128.copy()
for a in range(14):
    OM = OM @ G[a]


def selfcheck():
    for a in range(14):
        for b in range(14):
            ac = G[a] @ G[b] + G[b] @ G[a]
            assert np.array_equal(ac, (2 * CS * ETA[a] * I128) if a == b else 0 * I128)
        assert np.array_equal(OM @ G[a], -G[a] @ OM)
    assert np.array_equal(OM @ OM, I128)
    return True


def find_C(sign):
    """monomial C with C gamma_a = sign * gamma_a^T C for all a"""
    sym = [np.array_equal(g, g.T) for g in G]
    for cand in ([a for a in range(14) if not sym[a]], [a for a in range(14) if sym[a]]):
        C = I128.copy()
        for a in cand:
            C = C @ G[a]
        if all(np.array_equal(C @ G[a], sign * (G[a].T @ C)) for a in range(14)):
            return C
    return None


def cadj(X, C):
    """adjoint w.r.t. the bilinear form (x,y) = x^T C y :  X^* = C^-1 X^T C  (C is a signed permutation: C^-1 = C^T)"""
    return C.T @ X.T @ C


def g3(j, a, b):
    return G[j] @ G[a] @ G[b]


def zblock(j, b):
    return slice(j * NS, (j + 1) * NS), slice(b * NS, (b + 1) * NS)


NU = slice(NZ, NV)


def sigma(p):
    """frozen symbol, d_a -> p_a (lower index, orthonormal frame; integers)."""
    S = np.zeros((NV, NV), dtype=np.int64)
    for j in range(14):
        for b in range(14):
            if b == j: continue
            acc = np.zeros((NS, NS), dtype=np.int64)
            for a in range(14):
                if a == j or a == b or p[a] == 0: continue
                acc += ETA[a] * ETA[b] * p[a] * g3(j, a, b)
            r, c = zblock(j, b)
            S[r, c] = acc
        S[j * NS:(j + 1) * NS, NU] = p[j] * I128                 # (d_j nu)
        S[NU, j * NS:(j + 1) * NS] = ETA[j] * p[j] * I128         # -d0* zeta = + d^a zeta_a
    return S


def mass_blocks(T, Tadj):
    """T: list of 14 matrices T(e^_a) (128x128), Tadj: list of adjoints used in the nu-zeta block.
    returns (ZZ, ZN, NZb): the three zeroth-order blocks as NV x NV integer matrices
      ZZ: (out_j) += sum_ab eta_a eta_b gamma_jab T_a zeta_b
      ZN: (out_j) += T_j nu
      NZb: (out_nu) += - Tadj^a zeta_a = - eta_a Tadj_a zeta_a      (the sign eps_C is inside Tadj)"""
    dt = T[0].dtype
    ZZ = np.zeros((NV, NV), dtype=dt); ZN = np.zeros((NV, NV), dtype=dt); NZb = np.zeros((NV, NV), dtype=dt)
    for j in range(14):
        for b in range(14):
            if b == j: continue
            acc = np.zeros((NS, NS), dtype=dt)
            for a in range(14):
                if a == j or a == b: continue
                acc += (ETA[a] * ETA[b]) * (g3(j, a, b).astype(dt) @ T[a])
            r, c = zblock(j, b)
            ZZ[r, c] = acc
        ZN[j * NS:(j + 1) * NS, NU] = T[j]
        NZb[NU, j * NS:(j + 1) * NS] = -ETA[j] * Tadj[j]
    return ZZ, ZN, NZb


def T_chiral(s):
    """4*kappa*T_s(e^_a) = tau_a (1 + s Om) gamma_a   (integer)"""
    return [TAU[a] * ((I128 + s * OM) @ G[a]) for a in range(14)]


def T_plain():
    """4*kappa*(leading E3A link) = tau_a gamma_a"""
    return [TAU[a] * G[a] for a in range(14)]


def chir_proj_V(sz, sn):
    """diagonal 0/1 projector (as index arrays) on V: zeta with Om-chirality sz, nu with chirality sn.  OM is a signed
    permutation, not diagonal in this basis in general: return the matrix (1+s OM)/2 pieces times 2 as integer matrices."""
    P = np.zeros((NV, NV), dtype=np.int64)
    for j in range(14):
        P[j * NS:(j + 1) * NS, j * NS:(j + 1) * NS] = I128 + sz * OM
    P[NU, NU] = I128 + sn * OM
    return P          # = 2 * projector


# ----------------------------------------------------------------- modular linear algebra (p < 2^31, int64)
P1 = 2147483647
P2 = 2147483629


def rank_mod(A, p=P1):
    A = np.array(A, dtype=np.int64) % p
    n, m = A.shape
    r = 0
    for c in range(m):
        if r == n: break
        col = A[r:, c]
        nz = np.nonzero(col)[0]
        if nz.size == 0: continue
        i = r + nz[0]
        if i != r:
            A[[r, i]] = A[[i, r]]
        inv = pow(int(A[r, c]), p - 2, p)
        A[r] = (A[r] * inv) % p
        rows = np.nonzero(A[:, c])[0]
        rows = rows[rows != r]
        if rows.size:
            f = A[rows, c].copy()
            A[rows] = (A[rows] - (f[:, None] * A[r][None, :]) % p) % p
        r += 1
    return r


def inv_mod(A, p=P1):
    A = np.array(A, dtype=np.int64) % p
    n = A.shape[0]
    M = np.concatenate([A, np.eye(n, dtype=np.int64)], axis=1)
    for c in range(n):
        nz = np.nonzero(M[c:, c])[0]
        if nz.size == 0: raise ValueError('singular mod p')
        i = c + nz[0]
        if i != c: M[[c, i]] = M[[i, c]]
        inv = pow(int(M[c, c]), p - 2, p)
        M[c] = (M[c] * inv) % p
        rows = np.nonzero(M[:, c])[0]
        rows = rows[rows != c]
        if rows.size:
            f = M[rows, c].copy()
            M[rows] = (M[rows] - (f[:, None] * M[c][None, :]) % p) % p
    return M[:, n:]


def matmul_mod(A, B, p=P1):
    """exact modular product via 16-bit splitting and float64 BLAS (entries < 2^31)."""
    A = np.asarray(A, dtype=np.int64) % p; B = np.asarray(B, dtype=np.int64) % p
    n = A.shape[1]
    assert n * (2 ** 16) * (2 ** 16) < 2 ** 53
    Al = (A & 0xFFFF).astype(np.float64); Ah = (A >> 16).astype(np.float64)
    Bl = (B & 0xFFFF).astype(np.float64); Bh = (B >> 16).astype(np.float64)
    ll = (Al @ Bl).astype(np.int64) % p
    lh = ((Al @ Bh).astype(np.int64) % p + (Ah @ Bl).astype(np.int64) % p) % p
    hh = (Ah @ Bh).astype(np.int64) % p
    return (ll + (lh * (2 ** 16 % p)) % p + (hh * (2 ** 32 % p)) % p) % p


def charpoly_mod(A, p=P1):
    """characteristic polynomial det(x - A) mod p via Hessenberg reduction. returns list of coefficients c[0..n] (c[n] = 1)."""
    H = np.array(A, dtype=np.int64) % p
    n = H.shape[0]
    for k in range(n - 2):
        nz = np.nonzero(H[k + 1:, k])[0]
        if nz.size == 0: continue
        i = k + 1 + nz[0]
        if i != k + 1:
            H[[k + 1, i]] = H[[i, k + 1]]
            H[:, [k + 1, i]] = H[:, [i, k + 1]]
        inv = pow(int(H[k + 1, k]), p - 2, p)
        rows = k + 2 + np.nonzero(H[k + 2:, k])[0]
        if rows.size == 0: continue
        f = (H[rows, k] * inv) % p
        H[rows] = (H[rows] - (f[:, None] * H[k + 1][None, :]) % p) % p
        # column op: col_{k+1} += sum_i f_i col_i
        add = ((H[:, rows] * f[None, :]) % p).sum(axis=1) % p
        H[:, k + 1] = (H[:, k + 1] + add) % p
    # char poly of Hessenberg: p_0 = 1; p_{k+1}(x) = (x - h_kk) p_k - sum_{i<k} h_{ik} (prod_{j=i+1..k} h_{j,j-1}) p_i
    polys = np.zeros((n + 1, n + 1), dtype=np.int64)
    polys[0, 0] = 1
    for k in range(n):
        new = np.zeros(n + 1, dtype=np.int64)
        new[1:] = polys[k, :-1]
        new = (new - (int(H[k, k]) * polys[k]) % p) % p
        t = 1
        # products of subdiagonals
        coefs = np.zeros(k, dtype=np.int64)
        for i in range(k - 1, -1, -1):
            t = (t * int(H[i + 1, i])) % p
            if t == 0: break
            coefs[i] = (int(H[i, k]) * t) % p
        if k > 0:
            nzc = np.nonzero(coefs)[0]
            if nzc.size:
                sub = ((polys[nzc] * coefs[nzc][:, None]) % p).sum(axis=0) % p
                new = (new - sub) % p
        polys[k + 1] = new
    return [int(x) for x in polys[n]]
