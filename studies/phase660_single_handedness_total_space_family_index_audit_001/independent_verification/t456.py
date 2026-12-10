from lib import *
SP, SM = IDXM, IDXP   # study's S+ is my Omega=-1 half
wP, wM = spinor_weights(SP), spinor_weights(SM)
blocks = [(0, 5), (5, 2)]
LOR = {'L': (1, 1), 'R': (1, -1), 'L32': (3, 1), 'R32': (3, -1), 'vec': (2, 0), 'triv': (0, 0), '(1,0)': (2, 2), '(0,1)': (2, -2),
       '(3/2,0)': (3, 3), '(0,3/2)': (3, -3)}
INT = {'16': (1, 1, 1, 1, 1), '16b': (1, 1, 1, 1, -1), '144': (3, 1, 1, 1, 1), '144b': (3, 1, 1, 1, -1), '10': (2, 0, 0, 0, 0), '1': (0,) * 5,
       '45': (2, 2, 0, 0, 0), '126': (2, 2, 2, 2, 2), '126b': (2, 2, 2, 2, -2), '560': (3, 3, 1, 1, 1), '560b': (3, 3, 1, 1, -1)}


def decomp(X):
    res = {}
    dim = 0
    for ln, lw in LOR.items():
        for inn, iw in INT.items():
            m = mult(X, iw + lw, blocks)
            if m:
                res[(ln, inn)] = m
                dim += m * dimD(iw) * dimD(lw)
    return res, dim, sum(X.values())


def net(res):
    g = lambda k: res.get(k, 0)
    return (g(('L', '16')) - g(('L', '16b')), g(('L', '144')) - g(('L', '144b')), g(('L32', '16')) - g(('L32', '16b')))


print("== TASK 4 ==")
vb, vf = vec_weights([5, 6]), vec_weights([0, 1, 2, 3, 4])
table = {}
for nm, w in (('+', wP), ('-', wM)):
    r0 = decomp(w)
    rb = decomp(tensor(vb, w))
    rf = decomp(tensor(vf, w))
    rz = decomp(tensor(vb + vf, w))
    for lab, r in (("nu" + nm, r0), ("zeta%s base" % nm, rb), ("zeta%s fibre" % nm, rf), ("zeta" + nm, rz)):
        assert r[1] == r[2], (lab, r)
        print("%-12s dim %4d  content %s   net(16, 144, spin3/2 16) = %s" % (lab, r[1], r[0], net(r[0])))
        table[lab] = net(r[0])
    # self-conjugacy: conj swaps L<->R and 16<->16b, 144<->144b ; (1,1/2)<->(1/2,1)
    cj = {'L': 'R', 'R': 'L', 'L32': 'R32', 'R32': 'L32', '16': '16b', '16b': '16', '144': '144b', '144b': '144'}
    assert all(rz[0].get((cj[a], cj[b]), 0) == m for (a, b), m in rz[0].items())
print("family table (nu,zeta): sum ; one-form minus zero-form ; net144 ; net spin-3/2")
for a in '+-':
    for b in '+-':
        n, z = table['nu' + a], table['zeta' + b]
        print("  (%s,%s): %+d ; %+d ; %+d ; %+d" % (a, b, n[0] + z[0], z[0] - n[0], n[1] + z[1], n[2] + z[2]))

# Spin(7,7): V (x) S-
print("\nSpin(7,7) decomposition of V (x) S-:")
b7 = [(0, 7)]
X = tensor(vec_weights(range(7)), wM)
cands = {'S(+++++++)': (1,) * 7, 'S(++++++-)': (1,) * 6 + (-1,), '(3/2,1/2^6,+)': (3,) + (1,) * 6, '(3/2,1/2^6,-)': (3,) + (1,) * 5 + (-1,)}
hw = lambda w: mult(w, (1,) * 7, b7)
print("  highest weight of study S+ :", "(1/2^7,+)" if hw(wP) else "(1/2^7,-)", " S- :", "(1/2^7,+)" if hw(wM) else "(1/2^7,-)")
tot = 0
for nm, lam in cands.items():
    m = mult(X, lam, b7)
    print("  %-16s mult %d dim %d" % (nm, m, dimD(lam)))
    tot += m * dimD(lam)
print("  total", tot, "of", sum(X.values()))

print("\n== TASK 6 (invariant counts) ==")
V = vec_weights(range(7))
lamP = (1,) * 7 if hw(wP) else (1,) * 6 + (-1,)
lamM = (1,) * 7 if hw(wM) else (1,) * 6 + (-1,)
# trivial rep in S_a (x) S_b
print("  S+* = S- check: trivial in S+ x S-:", mult(tensor(wP, wM), (0,) * 7, b7), " in S+ x S+:", mult(tensor(wP, wP), (0,) * 7, b7))
Y = wP
for k in range(0, 4):
    if k:
        Y = tensor(V, Y)
    # invariants in V^k x S+ x S_b = Hom(S_b^*, V^k x S+) ; S+^* = S-, S-^* = S+
    eq = mult(Y, lamM, b7)   # b = + : S_b^* = S-
    op = mult(Y, lamP, b7)   # b = - : S_b^* = S+
    print("  k=%d: # invariants in V^k x S+ x S+ = %d ;  in V^k x S+ x S- = %d" % (k, eq, op))

print("\n== TASK 5 ==")
sub = np.ix_(SP, SP)
biv = [(a, b) for a, b in itertools.combinations(FIB, 2)]
Tg = np.array([(G[a] @ G[b])[sub] for a, b in biv])
Jr = J[sub]
AC = np.einsum('bij,cjk->bcik', Tg, Tg)
AC = AC + AC.transpose(1, 0, 2, 3)
d_real = np.einsum('aij,bcji->abc', Tg, AC)
d_J = np.einsum('aij,bcji->abc', np.einsum('ij,ajk->aik', Jr, Tg), AC)
print("45 generators; cubic symmetrised trace over real S+ (=2*(16+16b)): max|.| =", abs(d_real).max(), "; with J inserted (=> 16 minus 16b): max|.| =", abs(d_J).max())
print("  => tr_16 T_a{T_b,T_c} = (tr - i tr J)/4 = 0 for all", 45 * 46 * 47 // 6, "unordered triples (all 45^3 ordered ones checked)")
print("  single traces: max|tr T| =", abs(np.einsum('aii->a', Tg)).max(), " max|tr J T| =", abs(np.einsum('ij,aji->a', Jr, Tg)).max())
print("  control quadratic: tr T_a T_a (a=0):", np.trace(Tg[0] @ Tg[0]), " tr J T_a T_a:", np.trace(Jr @ Tg[0] @ Tg[0]))
# control: so(6) (P0..P5) on the sub-block with fibre-so(4) chirality fixed -> a 4 of su(4): cubic nonzero
chi4i = mm(*[G[i] for i in (7, 8, 9, 10)])[sub]
assert np.array_equal(chi4i @ chi4i, np.eye(64, dtype=np.int64))
Q = (np.eye(64, dtype=np.int64) + chi4i)
i6 = [k for k, (a, b) in enumerate(biv) if a < 6 and b < 6]
dc = np.einsum('ij,ajk,bcki->abc', Jr @ Q, Tg[i6], AC[np.ix_(i6, i6)])
print("  control so(6) on fixed-so(4)-chirality block with J: number of nonzero ordered triples:", int((dc != 0).sum()), "of", 15 ** 3)
# vector 10
eta = np.diag([ETA[i] for i in FIB])
Mv = []
for x, y in itertools.combinations(range(10), 2):
    m = np.zeros((10, 10), dtype=np.int64)
    m[x, y] = eta[y, y]
    m[y, x] = -eta[x, x]
    Mv.append(m)
Mv = np.array(Mv)
assert all(np.array_equal(m.T @ eta + eta @ m, 0 * eta) for m in Mv)
ACv = np.einsum('bij,cjk->bcik', Mv, Mv)
ACv = ACv + ACv.transpose(1, 0, 2, 3)
print("  vector 10: max|cubic| =", abs(np.einsum('aij,bcji->abc', Mv, ACv)).max(), " => 144: A(144)=16A(10)+10A(16)-A(16b)=0")
