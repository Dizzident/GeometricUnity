import numpy as np, pickle, sys
np.set_printoptions(linewidth=220, precision=5, suppress=True)
f = sys.argv[1]
r = pickle.load(open(f, "rb"))
S, C, M0, M1, B, chi = [r[k] for k in ["S13", "C", "M0", "M1", "B", "chi"]]
n = S.shape[0]
print(f, "n =", n, " cond(S_I) =", np.linalg.cond(S))
Si = np.linalg.inv(S)
def srt(v): return np.array(sorted(v, key=lambda z: (round(z.real, 6), round(z.imag, 6))))
print("eig chi:", srt(np.linalg.eigvals(chi)).real)
print("||chi C + C chi|| =", np.abs(chi@C + C@chi).max(), " ||chi S + S chi|| =", np.abs(chi@S+S@chi).max(), " ||chi B + B chi|| =", np.abs(chi@B+B@chi).max(), " ||[chi, M0]|| =", np.abs(chi@M0-M0@chi).max())
print("C_tan == C on the reduced space:", np.abs(r["C_tan"]-C).max())
print("exponents c (A ~ e^{c tau}, tau -> +inf), link off: eig 2 S^-1 C:\n", srt(np.linalg.eigvals(2*Si@C)))
for eps in [0.01, 0.1, 1.0]:
    print(f" eps={eps}: plain:", srt(np.linalg.eigvals(2*Si@(C+eps*M0))))
    print(f"          chiral:", srt(np.linalg.eigvals(2*Si@(C+eps*r['M0c']))))
print("irregular end (u -> inf): eig of 2 S^-1 M1 (plain):\n", srt(np.linalg.eigvals(2*Si@M1)))
print("   eig of 2 S^-1 M0 (plain):\n", srt(np.linalg.eigvals(2*Si@M0)))
print("   eig of 2 S^-1 M1c (chiral):\n", srt(np.linalg.eigvals(2*Si@r['M1c'])))
print("base term: eig of 2 S^-1 B:\n", srt(np.linalg.eigvals(2*Si@B)))
print("eig of S^-1 (frozen) pencil: roots p of det(p S + eps M(u)) / eps, u=0:", srt(np.linalg.eigvals(-Si@M0)))
for u in [0.75, 33/40, 0.875]:
    print(f"   u={u}: eig of -S^-1 (M0 - u M1):", srt(np.linalg.eigvals(-Si@(M0-u*M1))))
