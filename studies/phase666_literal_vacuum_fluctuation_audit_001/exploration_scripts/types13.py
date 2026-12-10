"""x667: explicit vectors of the stabiliser types inside one multi-parity block pair {K, K^c} for p along axis c.
W = p-perp (13 axes).  With K in W, |K| = m:
   form type  L^m(W):  v_w, v_c, v_6 and their partners  Lc v_w, Lc v_c, Lc v_6 (= v_5)       (<= 6 vectors)
   hook type  H_{m+1}(W): pairs (h, Lc h) with h in span{(j,K+j)}, j not in K+c                 (Clifford degrees m+1, m+2)
   hook type  H_{m-1}(W): pairs (h, Lc h) with h in span{(j,K-j)}, j in K                       (Clifford degrees m-1, m)
Vectors are dicts {global index: Fraction} in the upper basis of cl.py (orthonormal frames only).
"""
from fractions import Fraction as Fr
from cl import NAX, NM


def Lc(C, c, vec):
    """left Clifford multiplication by Gamma_c on the algebra factor (vectors with c not in J only)"""
    out = {}
    for idx, v in vec.items():
        b, J = divmod(idx, NM)
        assert not (J >> c) & 1
        out[b * NM + (J | (1 << c))] = v * int(C.sL[c][J])
    return out


def form_vectors(C, K, c):
    assert not (K >> c) & 1
    g = C.g; res = []
    vw = {j * NM + (K | (1 << j)): Fr(g[j] * int(C.sL[j][K])) for j in range(NAX) if j != c and not (K >> j) & 1}
    vc = {j * NM + (K ^ (1 << j)): Fr(C.eps * int(C.sL[j][K])) for j in range(NAX) if (K >> j) & 1}
    v6 = {c * NM + K: Fr(1)}
    m = bin(K).count('1')
    if vw: res.append(('w', m + 1, vw))
    if vc: res.append(('c', m - 1, vc))
    res.append(('6', m, v6))
    if vw: res.append(('Lw', m + 2, Lc(C, c, vw)))
    if vc: res.append(('Lc', m, Lc(C, c, vc)))
    res.append(('5', m + 1, Lc(C, c, v6)))
    return res


def hook_pairs(C, K, c, G):
    """returns list of (k, h, Lc h): k = index of the hook H_k(W) (= Clifford degree of h)."""
    m = bin(K).count('1'); res = []
    fv = {lab: v for lab, d, v in form_vectors(C, K, c)}
    free = [j for j in range(NAX) if j != c and not (K >> j) & 1]
    if len(free) >= 2:
        j1, j2 = free[0], free[1]
        i1 = j1 * NM + (K | (1 << j1)); i2 = j2 * NM + (K | (1 << j2))
        h = {i1: Fr(int(G[i2])) * fv['w'][i2], i2: -Fr(int(G[i1])) * fv['w'][i1]}
        res.append((m + 1, h, Lc(C, c, h)))
    inK = [j for j in range(NAX) if (K >> j) & 1]
    if len(inK) >= 2:
        j1, j2 = inK[0], inK[1]
        i1 = j1 * NM + (K ^ (1 << j1)); i2 = j2 * NM + (K ^ (1 << j2))
        h = {i1: Fr(int(G[i2])) * fv['c'][i2], i2: -Fr(int(G[i1])) * fv['c'][i1]}
        res.append((m - 1, h, Lc(C, c, h)))
    return res


def to_local(vec, idxrow):
    pos = {int(g): i for i, g in enumerate(idxrow)}
    out = [Fr(0)] * len(idxrow)
    for g, v in vec.items(): out[pos[g]] = v
    return out
