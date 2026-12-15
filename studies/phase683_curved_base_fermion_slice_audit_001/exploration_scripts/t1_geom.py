# validation of the frame, the Levi-Civita connection and the curvature on the slice
import numpy as np
from lib import *
np.set_printoptions(linewidth=200, precision=6, suppress=True)
for eta4, sL, name in [((1,-1,-1,-1), 1, "(7,7): base (+,-,-,-), L>0"), ((1,1,1,1), 1, "(13,1): base (+,+,+,+), L>0"),
                       ((-1,1,1,1), 1, "(9,5): base (-,+,+,+), L>0"), ((1,-1,-1,-1), -1, "(5,9): base (+,-,-,-), L<0")]:
    g = Geo(eta4, sL)
    print(name, " frame signs", g.eta.astype(int), " (p,q)=", (int((g.eta>0).sum()), int((g.eta<0).sum())))
    # metric compatibility / torsion
    om = g.om
    assert np.allclose(om, -np.transpose(om, (0,2,1)))
    tor = om - np.transpose(om,(1,0,2)) - g.C
    assert np.allclose(tor, 0)
    for Ks in [0.0, 0.37, -0.8]:
        R = g.riemann(Ks)
        # first Bianchi
        Rl = np.einsum('abcd,d->abcd', R, g.eta)  # lower last
        bi = Rl + np.transpose(Rl,(1,2,0,3)) + np.transpose(Rl,(2,0,1,3))
        ric = g.ricci(Ks)
        ricg = np.diag(ric) * g.eta
        off = np.abs(ric - np.diag(np.diag(ric))).max()
        Rs = ricg.sum()
        G = ricg - Rs/2
        print(f"  K/s={Ks:+.2f}: Bianchi {np.abs(bi).max():.1e} offdiag {off:.1e}  Ric/g H {ricg[:4]}  nine {ricg[4:13]} tr {ricg[13]:.4f}  R={Rs:.4f}")
        print(f"            Einstein/g: H {(-G)[:1]}, tr {-G[13]:.4f}, nine {(-G)[4]:.4f}   expected (a-3u,a-6u,b-6u) with u=K L/s: {leg_values(Ks*sL)}  times sign L")
    # scalar Laplacian along tau: mean curvature term
    div = sum(g.eta[a]*g.om[a, 13, a] for a in range(14))  # div e_I = sum_a eta_a <nabla_a e_I, e_a>
    print("  cI =", g.cI, " div e_I =", div, " => box on f(tau) = eta_I (e_I e_I + div e_I e_I) = ", g.eta[13]*4*g.cI**2, "* (d_tau^2 +", -div/(2*g.cI), "d_tau)")
