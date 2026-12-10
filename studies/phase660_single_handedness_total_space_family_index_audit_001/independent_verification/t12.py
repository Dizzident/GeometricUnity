from lib import *
import sys
print("== TASK 1 ==")
# Clifford relations
ok = True
for a in range(14):
    for b in range(14):
        ac = G[a] @ G[b] + G[b] @ G[a]
        want = 2 * ETA[a] * E if a == b else 0 * E
        ok &= np.array_equal(ac, want)
print("Clifford relations, real 128x128, signature (7,7):", ok)
print("Omega^2=+1:", np.array_equal(OMEGA @ OMEGA, E), " Omega diagonal:", np.array_equal(OMEGA, np.diag(np.diag(OMEGA))),
      " anticommutes with all gammas:", all(np.array_equal(OMEGA @ g, -g @ OMEGA) for g in G))
print("J^2=-1:", np.array_equal(J @ J, -E), " V4^2=-1:", np.array_equal(V4 @ V4, -E), " V4*J = +-Omega:",
      np.array_equal(V4 @ J, OMEGA), np.array_equal(V4 @ J, -OMEGA))
for h in Hc:
    assert np.allclose(h @ h, E)
for h1 in Hc:
    for h2 in Hc:
        assert np.allclose(h1 @ h2, h2 @ h1)
wA = spinor_weights(IDXP)
wB = spinor_weights(IDXM)


def classify(w):
    cnt = Counter()
    for s, m in w.items():
        cnt[(s[5] * s[6], s[0] * s[1] * s[2] * s[3] * s[4])] += m
    return dict(cnt)


print("half A (Omega=%d): n weights %d, max mult %d, (chi4,chi10) counts %s" % (om[IDXP[0]], len(wA), max(wA.values()), classify(wA)))
print("half B (Omega=%d): n weights %d, max mult %d, (chi4,chi10) counts %s" % (om[IDXM[0]], len(wB), max(wB.values()), classify(wB)))
# irreducible decomposition under D5 x D2 by alternating sum
blocks = [(0, 5), (5, 2)]
LOR = {'L': (1, 1), 'R': (1, -1), 'L32': (3, 1), 'R32': (3, -1), 'vec': (2, 0), 'triv': (0, 0)}
INT = {'16': (1, 1, 1, 1, 1), '16b': (1, 1, 1, 1, -1), '144': (3, 1, 1, 1, 1), '144b': (3, 1, 1, 1, -1), '10': (2, 0, 0, 0, 0), '1': (0,) * 5}


def decomp(X, lor=LOR, internal=INT):
    res = {}
    dim = 0
    for ln, lw in lor.items():
        for inn, iw in internal.items():
            m = mult(X, iw + lw, blocks)
            if m:
                res[(ln, inn)] = m
                dim += m * dimD(iw) * dimD(lw)
    return res, dim, sum(X.values())


print("half A decomposition:", decomp(wA))
print("half B decomposition:", decomp(wB))
# conjugation: real matrices; H0..H3,H6 real (weights preserved), H4,H5 imaginary (weights flip)
print("H4, H5 purely imaginary:", np.allclose(Hc[4].real, 0), np.allclose(Hc[5].real, 0), "; others real:",
      all(np.allclose(Hc[k].imag, 0) for k in (0, 1, 2, 3, 6)))
conjA = Counter({tuple(s[:4]) + (-s[4], -s[5], s[6]): m for s, m in wA.items()})
print("conj maps weight set of half A to itself:", conjA == wA, "; conj((L;16) weights) == (R;16b) weights:",
      {tuple(s[:4]) + (-s[4], -s[5], s[6]) for s in wA if s[5] * s[6] == 1} == {s for s in wA if s[5] * s[6] == -1})

# commutant of spin(1,3)+spin(6,4) on real S+ (64 real)
for name, idx in (("A", IDXP), ("B", IDXM)):
    sub = np.ix_(idx, idx)
    gens = [g[sub] for g in chain(BASE) + chain(FIB)]
    diags = [np.diag((P[k] @ N[k])[sub]) for k in (0, 1, 2, 3, 6)]
    m, nul, nulf, basis = inv_space(gens, diags, 64, 'comm')
    Jr = J[sub]
    isol = all(np.array_equal(g @ Jr, Jr @ g) for g in gens)
    print("half %s: commutant of spin(1,3)+spin(6,4) on real 64: unknowns %d, nullity<=%d (mod p), float nullity %d; J commutes: %s"
          % (name, m, nul, nulf, isol))
    # internal group alone: commutant on real 64 should be M_2-type from Lorentz doublet: check dimension
    gens2 = [g[sub] for g in chain(FIB)]
    diags2 = [np.diag((P[k] @ N[k])[sub]) for k in (0, 1, 2, 3)]
    m, nul, nulf, basis = inv_space(gens2, diags2, 64, 'comm')
    print("   commutant of spin(6,4) alone on real 64: nullity<=%d, float %d  (complex type 16 (+) 16b, each x2 from the Lorentz doublet: expect 2*4=8; real or quaternionic type would give 16)" % (nul, nulf))

print("== TASK 2 ==")
gens = chain(list(range(14)))
diags = [np.diag(P[k] @ N[k]) for k in range(7)]
m, nul, nulf, basis = inv_space(gens, diags, 128, 'form')
print("Spin(7,7)-invariant bilinear forms on R^128: unknowns %d nullity<=%d float %d" % (m, nul, nulf))
CO = C @ OMEGA
allb = all_biv(list(range(14)))
print("C invariant:", all(np.array_equal(g.T @ C + C @ g, 0 * E) for g in allb), " C Omega invariant:",
      all(np.array_equal(g.T @ CO + CO @ g, 0 * E) for g in allb))
print("C^T=-C:", np.array_equal(C.T, -C), " (C Omega)^T=+C Omega:", np.array_equal(CO.T, CO))
for nm, B in (("C", C), ("C Omega", CO)):
    print(nm, "blocks S+S+ zero:", not B[np.ix_(IDXP, IDXP)].any(), " S-S- zero:", not B[np.ix_(IDXM, IDXM)].any(),
          " S+S- nonzero:", bool(B[np.ix_(IDXP, IDXM)].any()))
m, nul, nulf, basis = inv_space(gens, diags, 128, 'comm')
print("commutant of spin(7,7) on R^128: nullity<=%d float %d" % (nul, nulf))


def sym(M):
    if not M.any():
        return 0
    if np.array_equal(M.T, M):
        return 1
    if np.array_equal(M.T, -M):
        return -1
    return None


for nm, idx in (("A", IDXP), ("B", IDXM)):
    sub = np.ix_(idx, idx)
    print("half", nm, " sym(C Gamma_a):", [sym((C @ G[a])[sub]) for a in range(14)])
    print("half", nm, " sym(C Omega Gamma_a):", [sym((CO @ G[a])[sub]) for a in range(14)])
    print("half", nm, " sym(C Gamma_a J): base", [sym((C @ G[a] @ J)[sub]) for a in BASE], " fibre", [sym((C @ G[a] @ J)[sub]) for a in FIB])
    print("half", nm, " sym(C Gamma_a V4): base", [sym((C @ G[a] @ V4)[sub]) for a in BASE], " fibre", [sym((C @ G[a] @ V4)[sub]) for a in FIB])
print("full 128: sym(C Gamma_a):", [sym(C @ G[a]) for a in range(14)])
print("full 128: sym(C Omega Gamma_a):", [sym(CO @ G[a]) for a in range(14)])

# form decomposition of S+ (x) S+ by ranks
sub = np.ix_(IDXP, IDXP)
res = {}
vecs = []
for k in (1, 3, 5, 7):
    cnt = Counter()
    for I in itertools.combinations(range(14), k):
        if k == 7 and 0 not in I:
            continue  # dual half (Gamma_I Omega ~ Gamma_{I^c})
        M = (C @ mm(*[G[i] for i in I]))[sub]
        cnt[sym(M)] += 1
        vecs.append(M.reshape(-1))
    res[k] = dict(cnt)
print("S+ x S+ : C Gamma_I symmetry by rank {rank: {sign: count}} :", res)
for k in (0, 2, 4, 6):
    I = tuple(range(k))
    M = (C @ mm(*[G[i] for i in I]))[sub] if k else C[sub]
    assert not M.any()
V = np.array(vecs)
Gm = V @ V.T
print("number of forms", len(vecs), " Gram rank mod p:", rank_modp(Gm), "(4096 = 64^2 means they span all bilinears)")
print("Lambda^2 dim", 64 * 63 // 2, "= 14+2002 =", 14 + 2002, "; Sym^2 dim", 64 * 65 // 2, "= 364+1716 =", 364 + 1716)

# split symmetry: vector-valued invariant bilinears, count by solving for time-component invariants is in t3
