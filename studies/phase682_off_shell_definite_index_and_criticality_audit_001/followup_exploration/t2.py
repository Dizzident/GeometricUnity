import numpy as np, torch, lib683, lib682, pickle, glob
FR = lib683.FamR(); rng = np.random.default_rng(1)
for r in (0, 0.5, 2, 3, -0.7, 1.3):
    F = lib682.Fam(r); bad = 0; bad2 = 0
    for t in range(10):
        T = FR.sc * rng.normal(size=59) * 0.3; kap = rng.normal() * 3
        i1 = [F.index(b, T, kap)[0] for b in range(4)]; i2 = [x[0] for x in FR.indices(T, kap, r)]
        Tt = torch.tensor(T)[None]; kt = torch.tensor([kap]); rt = torch.tensor([float(r)])
        i3 = []
        for b in range(4):
            l = FR.lam(b, Tt, kt, rt)[0].numpy(); i3.append((int((l > 0).sum()), int((l < 0).sum())))
        bad += (i1 != i2); bad2 += (i1 != i3)
    print('r', r, 'route1 lib682 vs FamR mismatches', bad, '; torch route mismatches', bad2, 'last', i1)
# on-shell G check vs lib682
F = lib682.Fam(0.5); T = FR.sc * rng.normal(size=59); y = np.concatenate([T / FR.sc, [1.3, 0.5]]); print('G dev', np.abs(FR.G(y) * FR.sc - F.G(T, 1.3)).max())
J = FR.Jy(y); h = 1e-6; Jn = np.array([(FR.G(y + h * e) - FR.G(y - h * e)) / (2 * h) for e in np.eye(61)]).T; print('J dev', np.abs(J - Jn).max() / np.abs(J).max())
# r -> -r ?
for t in range(3):
    T = FR.sc * rng.normal(size=59) * 0.3; kap = rng.normal() * 3
    print('r=0.6', [x[0] for x in FR.indices(T, kap, 0.6)], 'r=-0.6', [x[0] for x in FR.indices(T, kap, -0.6)])
