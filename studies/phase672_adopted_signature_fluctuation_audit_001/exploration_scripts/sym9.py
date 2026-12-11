"""x669 Part 2: symbols of the gauge-perpendicular family on V = R^n (x) Cl (own implementation).
Index of V: (b, J) -> b*N + J.   One-form components lower; metric sigma_a.
 (L t)_j  = sum_{a,b} sigma_a sigma_b p_a Gamma_jab t_b        (left multiplication)
 (R t)_j  = sum_{a,b} sigma_a sigma_b p_a t_b Gamma_jab        (right multiplication)
 (L' t)_j = sum ... (Omega Gamma_jab) t_b ,  (R' t)_j = sum ... t_b (Omega Gamma_jab)
E3A = -(L+R); E3C = i(L-R) on the u-type real form (or (L-R) on real Cl); Omega-partners with L',R'.
"""
import numpy as np, scipy.sparse as sp
from scipy.sparse.csgraph import connected_components
from cl9 import Cl, perm_sign3

def build_LR(cl, p, omega=True):
    """returns dict of integer sparse matrices L,R,(Lp,Rp) for integer covector p (list of ints)."""
    n, N = cl.n, cl.N
    J = np.arange(N, dtype=np.int64)
    full = cl.full
    rows = {k: [] for k in ('L', 'R', 'Lp', 'Rp')}
    cols = {k: [] for k in rows}
    vals = {k: [] for k in rows}
    if omega:
        sOmJ = cl.sign(full, J)      # Omega e_J = sOmJ e_{J^c}
        sJOm = cl.sign(J, full)      # e_J Omega = sJOm e_{J^c}
    for a in range(n):
        if p[a] == 0: continue
        for b in range(n):
            if b == a: continue
            for j in range(n):
                if j == a or j == b: continue
                m = (1 << j) | (1 << a) | (1 << b)
                c = cl.q[a] * cl.q[b] * p[a] * perm_sign3(j, a, b)
                out = J ^ m
                sl = cl.sign(m, J)       # Gamma e_J
                sr = cl.sign(J, m)       # e_J Gamma
                rows['L'].append(j * N + out); cols['L'].append(b * N + J); vals['L'].append(c * sl)
                rows['R'].append(j * N + out); cols['R'].append(b * N + J); vals['R'].append(c * sr)
                if omega:
                    # Omega Gamma e_J = sl * Omega e_out = sl * sOm[out] e_{out^c}
                    rows['Lp'].append(j * N + (out ^ full)); cols['Lp'].append(b * N + J); vals['Lp'].append(c * sl * sOmJ[out])
                    # e_J Omega Gamma = sJOm[J] e_{J^c} Gamma = sJOm[J] * sign(J^c, m) e_{J^c ^ m}
                    rows['Rp'].append(j * N + (out ^ full)); cols['Rp'].append(b * N + J)
                    vals['Rp'].append(c * sJOm * cl.sign(J ^ full, m))
    res = {}
    for k in rows:
        if not rows[k]: continue
        r = np.concatenate(rows[k]); c_ = np.concatenate(cols[k]); v = np.concatenate(vals[k])
        res[k] = sp.csr_matrix((v, (r, c_)), shape=(n * N, n * N), dtype=np.int64)
    return res

def components(mats):
    """bipartite connected components of the union pattern. returns list of (rowidx, colidx) grouped by shape."""
    pat = None
    for m in mats:
        a = abs(m)
        pat = a if pat is None else pat + a
    pat = pat.tocsr(); pat.data[:] = 1
    M = pat.shape[0]
    big = sp.bmat([[None, pat], [pat.T, None]], format='csr')
    nc, lab = connected_components(big, directed=False)
    rl = lab[:M]; cl_ = lab[M:]
    order_r = np.argsort(rl, kind='stable'); order_c = np.argsort(cl_, kind='stable')
    cnt_r = np.bincount(rl, minlength=nc); cnt_c = np.bincount(cl_, minlength=nc)
    start_r = np.concatenate([[0], np.cumsum(cnt_r)]); start_c = np.concatenate([[0], np.cumsum(cnt_c)])
    comps = []
    for k in range(nc):
        if cnt_r[k] == 0 or cnt_c[k] == 0: continue
        comps.append((order_r[start_r[k]:start_r[k + 1]], order_c[start_c[k]:start_c[k + 1]]))
    return comps

def extract_blocks(mat, comps):
    """dense stack (nb, R, C) of blocks (padded with zeros); mat csr (int64 or object-free)."""
    R = max(len(r) for r, c in comps); C = max(len(c) for r, c in comps)
    nb = len(comps)
    out = np.zeros((nb, R, C), dtype=np.int64)
    M = mat.shape[0]
    rpos = np.full(M, -1, dtype=np.int64); rblk = np.full(M, -1, dtype=np.int64)
    cpos = np.full(mat.shape[1], -1, dtype=np.int64)
    for k, (r, c) in enumerate(comps):
        rpos[r] = np.arange(len(r)); rblk[r] = k
        cpos[c] = np.arange(len(c))
    coo = mat.tocoo()
    out[rblk[coo.row], rpos[coo.row], cpos[coo.col]] += coo.data   # entries unique after csr sum
    return out

def batch_rank_mod(A, prime):
    """ranks of a stack of integer matrices mod prime (prime < 2^31). A: (nb, R, C) int64 (reduced copies made)."""
    A = np.mod(A, prime).astype(np.int64)
    nb, R, C = A.shape
    rk = np.zeros(nb, dtype=np.int64)
    ar = np.arange(nb)
    rowidx = np.arange(R)[None, :]
    for c in range(C):
        col = A[:, :, c]
        cand = (col != 0) & (rowidx >= rk[:, None])
        has = cand.any(axis=1)
        if not has.any(): continue
        piv = cand.argmax(axis=1)
        b = ar[has]
        pr = piv[has]; tr = rk[has]
        # swap rows pr <-> tr
        tmp = A[b, pr, :].copy()
        A[b, pr, :] = A[b, tr, :]
        A[b, tr, :] = tmp
        pv = A[b, tr, c]
        inv = modinv(pv, prime)
        prow = (A[b, tr, :] * inv[:, None]) % prime
        A[b, tr, :] = prow
        fac = A[b, :, c].copy()
        fac[np.arange(len(b)), tr] = 0
        A[b] = (A[b] - (fac[:, :, None] * prow[:, None, :]) % prime) % prime
        rk[has] += 1
    return rk

def modinv(x, prime):
    r = np.ones_like(x); base = x % prime; e = prime - 2
    while e:
        if e & 1: r = (r * base) % prime
        base = (base * base) % prime
        e >>= 1
    return r

def exact_rank(M):
    """exact rank of an integer matrix (list of lists / array of python ints) by fraction-free Bareiss."""
    A = [[int(x) for x in row] for row in M]
    R = len(A); C = len(A[0]) if R else 0
    rk = 0; prev = 1
    for c in range(C):
        piv = None
        for r in range(rk, R):
            if A[r][c] != 0: piv = r; break
        if piv is None: continue
        A[rk], A[piv] = A[piv], A[rk]
        pr = A[rk]; pv = pr[c]
        for r in range(rk + 1, R):
            row = A[r]; f = row[c]
            if f == 0:
                if pv != prev:
                    A[r] = [(pv * x) // prev for x in row]
                continue
            A[r] = [(pv * x - f * y) // prev for x, y in zip(row, pr)]
        prev = pv; rk += 1
        if rk == R: break
    return rk

P1 = 2147483629   # prime, = 1 mod 4
P2 = 2147483549   # prime, = 1 mod 4

def is_prime(n):
    if n < 2: return False
    for q in (2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37):
        if n % q == 0: return n == q
    d = n - 1; s = 0
    while d % 2 == 0: d //= 2; s += 1
    for a in (2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37):
        x = pow(a, d, n)
        if x in (1, n - 1): continue
        for _ in range(s - 1):
            x = x * x % n
            if x == n - 1: break
        else: return False
    return True

def sqrt_m1(prime):
    for g in range(2, 1000):
        x = pow(g, (prime - 1) // 4, prime)
        if x * x % prime == prime - 1: return x
    raise ValueError

def pick_primes():
    ps = []
    c = (1 << 31) - 1
    while len(ps) < 2:
        if c % 4 == 1 and is_prime(c): ps.append(c)
        c -= 2
    return ps
