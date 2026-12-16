"""[exact for the algebra identities via Fractions; float for the Clifford part] frame checks."""
import numpy as np, sys
from fractions import Fraction as F
from rs import Sys, load_frame
for Hf, lam in ((F(1, 4), '1/2'), (F(5, 4), '0.26')):
    fr = load_frame(Hf); d = fr['d']; eta = fr['eta']
    add = lambda x, y: (x[0] + y[0], x[1] + y[1]); mul = lambda x, y: (x[0]*y[0] + 2*x[1]*y[1], x[0]*y[1] + x[1]*y[0])
    Z = (F(0), F(0)); c = fr['c']; G = fr['Gam']
    # Jacobi [exact]
    bad = 0
    for a in range(d):
        for b in range(a):
            for e in range(b):
                for k in range(d):
                    s = Z
                    for f in range(d):
                        s = add(s, mul(c[a][b][f], c[f][e][k])); s = add(s, mul(c[b][e][f], c[f][a][k])); s = add(s, mul(c[e][a][f], c[f][b][k]))
                    bad += (s != Z)
    # torsion-free, metric compatible [exact]
    tf = mc = 0
    for a in range(d):
        for b in range(d):
            for k in range(d):
                # Gamma^k_ab - Gamma^k_ba = c_ab^k ; Gam[k][a][b] = eta_k Gamma^k_ab
                lhs = add(G[k][a][b], (-G[k][b][a][0], -G[k][b][a][1]))
                tf += (lhs != (eta[k] * c[a][b][k][0], eta[k] * c[a][b][k][1]))
                mc += (add(G[k][a][b], G[b][a][k]) != Z)
    S = Sys(Hf)
    # nabla gamma = 0: [Sig_a, gamma^b] + Gamma^b_{ac} gamma^c = 0
    r = 0
    for a in range(d):
        for b in range(d):
            X = S.Sig[a] @ S.gup[b] - S.gup[b] @ S.Sig[a] + sum(S.GamUp[b][a][cc] * S.gup[cc] for cc in range(d))
            r = max(r, abs(X).max())
    Ric = S.einstein(); Rs = sum(S.eta[a] * Ric[a, a] for a in range(d))
    mixed = np.array([Ric[a, a] * S.eta[a] for a in range(d)])
    off = abs(Ric - np.diag(np.diag(Ric))).max()
    Gmix = mixed - Rs / 2
    print(f"lam={lam} H={Hf}: Jacobi violations {bad}, torsion {tf}, metric-compat {mc} [exact]; nabla gamma residual {r:.1e} [float]")
    print("   mixed Ricci by leg:", {S.labels[a][0]: round(mixed[a], 12) for a in range(d)}, " offdiag", f"{off:.1e}", " R =", round(Rs, 12))
    print("   mixed Einstein (Ric - R/2) by leg:", {S.labels[a][0]: round(Gmix[a], 12) for a in range(d)})
    print("   div E_a:", {S.labels[a][0]: round(S.div[a], 6) for a in range(d) if abs(S.div[a]) > 0}, " (V legs:", [round(S.div[a], 6) for a in range(d) if S.labels[a][0] == 'V'], ")")
