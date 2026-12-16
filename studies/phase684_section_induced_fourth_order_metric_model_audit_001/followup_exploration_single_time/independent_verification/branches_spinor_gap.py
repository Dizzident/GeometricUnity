"""[float] robustness of the spinor branches: singular-value gaps, and a fine scan in ds for one plane."""
import numpy as np, io, contextlib
with contextlib.redirect_stdout(io.StringIO()):
    import branches_spinor as b
np.set_printoptions(precision=3, linewidth=200)
def sv(planes, eps, ds, kp=0.0):
    Ws, us = [], []
    for (i, j), e in zip(planes, eps):
        Wm, u = b.Wmat(i, j, e); Ws.append(Wm); us.append(u)
    K = b.null(np.vstack(Ws)); Up = np.array([b.vs @ u for u in us]); perp = b.null(Up.astype(complex)).real
    kV = b.kunit.astype(complex)
    for u_, s_ in zip(Up, ds): kV = kV - s_ * u_ / np.sqrt(2)
    kre = perp[:, 0] * kp; kV = kV + 1j * kre
    w2 = kre @ kre + 5 / 16 - sum(s * s for s in ds) / 2
    om = np.sqrt(complex(w2))
    return np.sort(np.linalg.svd((b.Ham(kV) - om * np.eye(128)) @ K, compute_uv=False))[:4], om
for ds in ((0.25, 0.75), (0.25, 0.25), (0.75, 0.75), (0.5, 0.5)):
    s, om = sv([(1, 0), (3, 2)], (1, 1), ds, 0.7)
    print("two planes ds", ds, "omega", np.round(om, 6), "smallest singular values", s)
print("fine scan, one plane, ds in (0,2] step 1/200: values with a solution:")
hits = []
for i in range(1, 401):
    s, om = sv([(1, 0)], (1,), (i / 200,), 0.3)
    if s[0] < 1e-9: hits.append(i / 200)
print(hits)
print("fine scan, two planes, ds1,ds2 in (0,1.5] step 1/40:")
hits = []
for i in range(1, 61):
    for j in range(1, 61):
        s, om = sv([(1, 0), (3, 2)], (1, 1), (i / 40, j / 40), 0.3)
        if s[0] < 1e-9: hits.append((i / 40, j / 40))
print(hits)
