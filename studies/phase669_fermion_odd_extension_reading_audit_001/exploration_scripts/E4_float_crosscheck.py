# x670 E3 cross-check, FLOATING POINT (labelled as such), independent gamma-matrix representation (chiral),
# non-zero spatial momentum. L = -psibar_J [ G^{JAB} d_A + a G^{JB} + b g^{JB} ] psi_B, g = diag(-,+,+,+),
# plane wave exp(i p.x), p_0 = -E. Q(E) = -h K(E) = E*A1 + Q0 (Hermitian pencil); modes: generalised eigenvalues;
# norm sign: v^dagger A1 v.
import numpy as np, scipy.linalg as sla
s0 = np.eye(2); s1 = np.array([[0, 1], [1, 0]], complex); s2 = np.array([[0, -1j], [1j, 0]]); s3 = np.diag([1., -1.]).astype(complex)
gm = [np.kron(s1, s0)] + [np.kron(1j * s2, s) for s in (s1, s2, s3)]      # mostly-minus chiral gammas (upper index)
Gu = [1j * g for g in gm]                                                  # mostly-plus: {Gu^a,Gu^b} = 2 g^ab
g = np.diag([-1., 1., 1., 1.])
for x in range(4):
    for y in range(4):
        assert np.allclose(Gu[x] @ Gu[y] + Gu[y] @ Gu[x], 2 * g[x, y] * np.eye(4))
h = gm[0]
Gl = [g[x, x] * Gu[x] for x in range(4)]
assert all(np.allclose(h @ Gl[x], -Gl[x].conj().T @ h) for x in range(4))
def g3(J, A, B):
    return Gu[J] @ Gu[A] @ Gu[B] if len({J, A, B}) == 3 else np.zeros((4, 4), complex)
def pencil(a, b, k):
    A1 = np.zeros((16, 16), complex); Q0 = np.zeros((16, 16), complex)
    for J in range(4):
        for B in range(4):
            # K = i p_A G^{JAB} + a G^{JB} + b g^{JB},  p_0 = -E, p_i = k_i
            K_E = 1j * (-1.0) * g3(J, 0, B)
            K_0 = sum(1j * k[i - 1] * g3(J, i, B) for i in (1, 2, 3))
            K_0 = K_0 + (a * Gu[J] @ Gu[B] if J != B else b * g[J, J] * np.eye(4))
            A1[4 * J:4 * J + 4, 4 * B:4 * B + 4] = -h @ K_E
            Q0[4 * J:4 * J + 4, 4 * B:4 * B + 4] = -h @ K_0
    return A1, Q0
out = ["x670 E3 cross-check - FLOATING POINT, chiral representation, spatial momentum k = (0.3,-0.7,0.5)"]
k = np.array([0.3, -0.7, 0.5]); k2 = k @ k
for (a, b) in ((3., 0.), (0., 2.), (-24., 108.), (-1., 2.), (5., -3.)):
    A1, Q0 = pencil(a, b, k)
    assert np.allclose(A1, A1.conj().T) and np.allclose(Q0, Q0.conj().T)
    w, v = sla.eig(-Q0, A1)
    fin = [(w[i].real, v[:, i]) for i in range(16) if np.isfinite(w[i]) and abs(w[i]) < 1e6 and abs(w[i].imag) < 1e-7]
    rows = {}
    for E, vec in fin:
        nrm = (vec.conj() @ A1 @ vec).real
        m2 = E * E - k2
        key = round(np.sqrt(max(m2, 0.0)), 6)
        rows.setdefault(key, []).append(np.sign(E) * 0 + np.sign(nrm))
    pred32 = abs(b - a); mu = abs((b - a) * (3 * a + b) / (2 * b)) if b != 0 else None
    out.append("  (a,b) = (%g,%g): finite real modes %d ; masses sqrt(E^2-k^2) -> (count, norm signs): %s ; predicted |b-a| = %g, mu = %s"
               % (a, b, len(fin), {m: (len(s), sorted(set(int(x) for x in s))) for m, s in sorted(rows.items())}, pred32, mu))
print("\n".join(out))
open("/tmp/claude-1000/s/072839315055/scratchpad/x670/out_E4_float_crosscheck.txt", "w").write("\n".join(out) + "\n")
