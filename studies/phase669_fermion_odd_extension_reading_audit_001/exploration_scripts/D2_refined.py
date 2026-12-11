# x670 part D, supplement written AFTER the first D run (not predicted beforehand; recorded as such).
# For the symmetrised kinetic term K2 the curvature part of the variation can be written as E3A-type in BOTH
# channels, with remainders proportional to [T, G] (the A-covariant derivative of the contraction form):
#   P1(K2) = (1/2)(L+R) + (1/2) A2,   A2_j = sum M^a [G_jab, T^b]
#   P2(K2) = -(1/2)(L+R) + (1/2) B1,  B1_b = -sum [T^j, G_jab] M^a
# and L - R = A2 - A1 with A1_j = sum [T^a, G_jab] M^b, so the split "curvature part / remainder" is not unique.
import sys
import numpy as np
from cl import lcg
from D_support import build, G3, rand_M, contractions

OUT = []


def P(*a):
    s = " ".join(str(x) for x in a)
    print(s)
    OUT.append(s)
    sys.stdout.flush()


def run(m, w, mode, seed, sparse=False):
    G, sig, Gv, g3, n, N = build(m, w)
    d = N * w
    rnd = lcg(seed)
    Ts = rand_M(n, d, rnd, mode, N=N, w=w, G=Gv, sparse=sparse)
    if w > 1:
        Ps = [np.kron(np.eye(N, dtype=np.int64), np.array([[rnd(-2, 2) for _ in range(w)] for _ in range(w)], dtype=np.int64))
              for _ in range(n)]
    else:
        Ps = [rnd(1, 3) * np.eye(d, dtype=np.int64) for _ in range(n)]
    Ms = [Ps[a] + Ts[a] for a in range(n)]
    L, R = contractions(Ms, sig, g3, n)
    Z = lambda: np.zeros((d, d), dtype=np.int64)
    P1_K1, P1_K1p, P2_K1, P2_K1p, A1, A2, B1 = [], [], [], [], [], [], []
    for j in range(n):
        p1, p1p, a1, a2 = Z(), Z(), Z(), Z()
        for a in range(n):
            for b in range(n):
                Gm, s = G3(g3, j, a, b)
                if Gm is None:
                    continue
                c = s * sig[a] * sig[b]
                p1 += c * (Gm @ Ms[a] @ Ms[b])
                p1p += c * (Ms[a] @ Gm @ Ms[b])
                a1 += c * ((Ts[a] @ Gm - Gm @ Ts[a]) @ Ms[b])
                a2 += c * (Ms[a] @ (Gm @ Ts[b] - Ts[b] @ Gm))
        P1_K1.append(p1)
        P1_K1p.append(p1p)
        A1.append(a1)
        A2.append(a2)
    for b in range(n):
        p2, p2p, b1 = Z(), Z(), Z()
        for j in range(n):
            for a in range(n):
                Gm, s = G3(g3, j, a, b)
                if Gm is None:
                    continue
                c = s * sig[a] * sig[j]
                p2 -= c * (Ms[j] @ Gm @ Ms[a])
                p2p -= c * (Ms[j] @ Ms[a] @ Gm)
                b1 -= c * ((Ts[j] @ Gm - Gm @ Ts[j]) @ Ms[a])
        P2_K1.append(p2)
        P2_K1p.append(p2p)
        B1.append(b1)
    mx = max(int(np.abs(x).max()) for x in P1_K1 + P1_K1p + P2_K1 + P2_K1p)
    assert mx < 2 ** 40
    eq = lambda X, Y: all(np.array_equal(x, y) for x, y in zip(X, Y))
    add = lambda X, Y, cx=1, cy=1: [cx * x + cy * y for x, y in zip(X, Y)]
    P("[n=%d, dim W=%d, %s%s]" % (n, w, mode, ", sparse" if sparse else ""))
    P("   P1(K1) == L :", eq(P1_K1, L), "| P1(K1p) == L + A1 :", eq(P1_K1p, add(L, A1)), "| P1(K1p) == R + A2 :", eq(P1_K1p, add(R, A2)),
      "| L - R == A2 - A1 :", eq(add(L, R, 1, -1), add(A2, A1, 1, -1)))
    P("   P2(K1) == -L + B1 :", eq(P2_K1, add(L, B1, -1, 1)), "| P2(K1p) == -R :", eq(P2_K1p, [-x for x in R]))
    # K2 = (K1 + K1p)/2 : twice the K2 quantities
    two_P1 = add(P1_K1, P1_K1p)
    two_P2 = add(P2_K1, P2_K1p)
    P("   2 P1(K2) == (L+R) + A2 [= -E3A(F) + A2] :", eq(two_P1, add(add(L, R), A2)),
      "| 2 P2(K2) == -(L+R) + B1 [= +E3A(F) + B1] :", eq(two_P2, add([-x for x in add(L, R)], B1)))
    nzc = lambda X: sum(int(np.count_nonzero(x)) for x in X)
    P("   remainders: non-zero entries  A1 %d, A2 %d, B1 %d, (L-R) %d  of %d" % (nzc(A1), nzc(A2), nzc(B1), nzc(add(L, R, 1, -1)), n * d * d))


def main():
    P("x670 part D supplement (post-hoc decomposition for the symmetrised kinetic term K2); exact integers")
    run(2, 1, "draft", 41)
    run(3, 1, "draft", 42)
    run(3, 2, "internal", 43)
    run(7, 1, "draft", 44, sparse=True)
    with open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_D2_refined.txt", "w") as f:
        f.write("\n".join(OUT) + "\n")


if __name__ == "__main__":
    main()
