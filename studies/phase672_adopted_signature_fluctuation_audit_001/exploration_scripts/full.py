"""x673 full-V operators in an ORTHONORMAL (7,7) frame ordered as the geometry's axes (e0..e3 | S01,S02,S03,S12,S13,S23 | D0,D1,D2 | I).
V index (b,J) -> b*N + J; all one-form components LOWER; q_a = sign of g_a.  Integer sparse matrices.
T_a = (chat_a / (4 kappa)) (1 + s Om) gamma_a,  chat = 21 on {0,1,2,3,13}, 15 on the nine traceless fibre axes  (T = -(1/kappa) O_s(F_B)).
"""
import numpy as np, scipy.sparse as sp
from cl9 import Cl, perm_sign3, popcount
import sym9
Q = [1, -1, -1, -1, -1, -1, -1, 1, 1, 1, 1, 1, 1, -1]
CHAT = [21, 21, 21, 21, 15, 15, 15, 15, 15, 15, 15, 15, 15, 21]
n = 14; N = 1 << n; FULL = N - 1; DIM = n * N
cl = Cl(Q)
J = np.arange(N, dtype=np.int64)
POP = popcount(J)
PAR = POP & 1


def mono(c1m1, c2m2):
    (c1, m1), (c2, m2) = c1m1, c2m2
    return (c1 * c2 * int(cl.sign(m1, m2)), m1 ^ m2)


def mlist(*lists):
    """product of sums of signed monomials"""
    cur = [(1, 0)]
    for L in lists:
        cur = [mono(x, y) for x in cur for y in L]
    acc = {}
    for c, m in cur: acc[m] = acc.get(m, 0) + c
    return [(c, m) for m, c in acc.items() if c != 0]


def lr(mL, mR):
    """X = e_J -> e_mL e_J e_mR = cf[J] e_{J ^ mL ^ mR}"""
    return cl.sign(mL, J) * cl.sign(mL ^ J, mR)


def Pm(s): return [(1, 0), (s, FULL)]       # 1 + s Om  (Om = gamma_0...gamma_13, Om^2 = +1 checked by caller)


def G3(j, a, b):
    return [(perm_sign3(j, a, b), (1 << j) | (1 << a) | (1 << b))]


class Acc:
    def __init__(self): self.d = {}
    def add(self, j, b, mask, cf):
        k = (j, b, mask)
        if k in self.d: self.d[k] = self.d[k] + cf
        else: self.d[k] = cf.copy()
    def matrix(self):
        rows = []; cols = []; vals = []
        for (j, b, mask), cf in self.d.items():
            nz = np.nonzero(cf)[0]
            if len(nz) == 0: continue
            rows.append(j * N + (nz ^ mask)); cols.append(b * N + nz); vals.append(cf[nz])
        if not rows: return sp.csr_matrix((DIM, DIM), dtype=np.int64)
        return sp.csr_matrix((np.concatenate(vals), (np.concatenate(rows), np.concatenate(cols))), shape=(DIM, DIM), dtype=np.int64)


def symbol(p, cL, cR, pre):
    """(sigma(p) t)_j = sum_{a,b} q_a q_b p_a ( cL * M G_jab t_b + cR * t_b M G_jab ),  M = pre (list of signed monomials)"""
    A = Acc()
    for a in range(n):
        if p[a] == 0: continue
        for b in range(n):
            if b == a: continue
            for j in range(n):
                if j in (a, b): continue
                f = Q[a] * Q[b] * p[a]
                for (c, m) in mlist(pre, G3(j, a, b)):
                    if cL: A.add(j, b, m, (f * c * cL) * lr(m, 0))
                    if cR: A.add(j, b, m, (f * c * cR) * lr(0, m))
    return A.matrix()


def alg(s, cL=-1, cR=-1, chiral=True, Tlist=None):
    """4 kappa x (A t)_j,  (A t)_j = sum_{a != b, j} q_a q_b ( cL M G_jab W + cR W M G_jab ),  W = [T_a, t_b],  T_a = chat_a/(4 kappa) (1 + s Om) gamma_a."""
    A = Acc(); pre = Pm(s) if chiral else [(1, 0)]
    for a in range(n):
        Ta = mlist(Pm(s), [(CHAT[a], 1 << a)]) if Tlist is None else Tlist[a]
        for b in range(n):
            if b == a: continue
            for j in range(n):
                if j in (a, b): continue
                f = Q[a] * Q[b]
                M3 = mlist(pre, G3(j, a, b))
                # cL * M3 (Ta t - t Ta) + cR * (Ta t - t Ta) M3
                for (c3, m3) in M3:
                    for (ct, mt) in Ta:
                        cm, mm = mono((c3, m3), (ct, mt))               # M3 Ta t
                        if cL: A.add(j, b, mm, (f * cL * cm) * lr(mm, 0))
                        if cL: A.add(j, b, m3 ^ mt, (-f * cL * c3 * ct) * lr(m3, mt))     # - M3 t Ta
                        if cR: A.add(j, b, m3 ^ mt, (f * cR * c3 * ct) * lr(mt, m3))      # Ta t M3
                        cm2, mm2 = mono((ct, mt), (c3, m3))             # - t Ta M3
                        if cR: A.add(j, b, mm2, (-f * cR * cm2) * lr(0, mm2))
    return A.matrix()


def diag_on_cl(vec):
    return sp.diags(np.tile(vec.astype(np.int64), n), dtype=np.int64, format='csr')


def left_omega():
    """t_b -> Om t_b on V"""
    cf = lr(FULL, 0)
    return sp.csr_matrix((np.tile(cf, n), (np.concatenate([b * N + (J ^ FULL) for b in range(n)]), np.arange(DIM))), shape=(DIM, DIM), dtype=np.int64)


def right_omega():
    cf = lr(0, FULL)
    return sp.csr_matrix((np.tile(cf, n), (np.concatenate([b * N + (J ^ FULL) for b in range(n)]), np.arange(DIM))), shape=(DIM, DIM), dtype=np.int64)


def charge_projectors():
    """2 x projectors (integer): returns (2Pi_plus, 2Pi_0, 2Pi_minus)"""
    ev = diag_on_cl(1 - PAR); od = diag_on_cl(PAR); LO = left_omega()
    return (od + LO @ od).tocsr(), (2 * ev).tocsr(), (od - LO @ od).tocsr()


def gram_gl():
    """diag form of <s,t> = sum_j q_j (-scal(s_j t_j)) in lower components"""
    sq = cl.sign(J, J)
    return np.concatenate([Q[b] * (-sq) for b in range(n)]).astype(np.int64)


P1 = 2147483629; P2 = 2147483549


def extract_sub(mat_coo, comps_sub, rblk, rpos, cpos, k0):
    R = max(len(r) for r, c in comps_sub); C = max(len(c) for r, c in comps_sub)
    out = np.zeros((len(comps_sub), R, C), dtype=np.int64)
    kb = rblk[mat_coo.row] - k0
    sel = (kb >= 0) & (kb < len(comps_sub))
    np.add.at(out, (kb[sel], rpos[mat_coo.row[sel]], cpos[mat_coo.col[sel]]), mat_coo.data[sel])
    return out


def total_rank(comps, M, primes=(P1, P2)):
    """sum of block ranks of M mod each prime; comps must be the components of a pattern containing M's pattern (checked)."""
    comps = sorted(comps, key=lambda rc: (len(rc[0]), len(rc[1])))
    rblk = np.full(M.shape[0], -1, dtype=np.int64); rpos = np.full(M.shape[0], -1, dtype=np.int64)
    cblk = np.full(M.shape[1], -1, dtype=np.int64); cpos = np.full(M.shape[1], -1, dtype=np.int64)
    for k, (r, c) in enumerate(comps):
        rblk[r] = k; rpos[r] = np.arange(len(r)); cblk[c] = k; cpos[c] = np.arange(len(c))
    coo = M.tocoo()
    nzm = coo.data != 0
    assert np.all(rblk[coo.row[nzm]] == cblk[coo.col[nzm]]) and np.all(rblk[coo.row[nzm]] >= 0), 'matrix not block-compatible with the components'
    out = [0 for _ in primes]
    i = 0
    while i < len(comps):
        shp = (len(comps[i][0]), len(comps[i][1])); j = i
        while j < len(comps) and (len(comps[j][0]), len(comps[j][1])) == shp and j - i < 2048: j += 1
        B = extract_sub(coo, comps[i:j], rblk, rpos, cpos, i)
        for t, p in enumerate(primes): out[t] += int(sym9.batch_rank_mod(B, p).sum())
        i = j
    return out


def shapes_of(comps):
    shapes = {}
    for r, c in comps: shapes[(len(r), len(c))] = shapes.get((len(r), len(c)), 0) + 1
    return shapes
