import numpy as np, pickle, sys
np.set_printoptions(linewidth=250, precision=6, suppress=True)
r = pickle.load(open(sys.argv[1], "rb"))
S = r["S13"]; Si = np.linalg.inv(S); n = S.shape[0]
mats = {k: 2*Si@r[k] for k in ["C", "M0", "M1", "B", "M0c", "M1c"]}
rows = [np.kron(np.eye(n), m) - np.kron(m.T, np.eye(n)) for m in [mats[k] for k in ["C","M0","M1","B"]]]
u_, s_, vh = np.linalg.svd(np.vstack(rows))
k = int((s_ < 1e-8*s_[0]).sum())
rng = np.random.default_rng(0)
Q = sum(rng.standard_normal()*vh[-1-i].conj().reshape(n, n).T for i in range(k))
w, U = np.linalg.eig(Q)
vals = np.round(w, 5); uniq = []
for v in vals:
    if not any(abs(v-x) < 1e-4 for x in uniq): uniq.append(v)
out = {}
for bi, v in enumerate(uniq):
    idx = np.where(np.abs(vals-v) < 1e-4)[0]
    Ub = U[:, idx]
    # restrict: m Ub = Ub mb
    sub = {kn: np.linalg.lstsq(Ub, m@Ub, rcond=None)[0] for kn, m in mats.items()}
    # eigenbasis of M0
    w0, V0 = np.linalg.eig(sub["M0"])
    o = np.argsort([abs(abs(x)-99) for x in w0]); V0 = V0[:, o]; w0 = w0[o]
    # order: e1 (|99|), then +-105 with sign order by imag descending
    o2 = [0] + sorted([1, 2], key=lambda i: -w0[i].imag)
    V0 = V0[:, o2]; w0 = w0[o2]
    sub = {kn: np.linalg.solve(V0, m@V0) for kn, m in sub.items()}
    # normalise B[1,2] = B[2,1]
    B = sub["B"]
    sc = np.sqrt(B[2,1]/B[1,2])     # rescale e3 by sc: B12 -> B12*sc, B21 -> B21/sc
    D = np.diag([1, 1, sc]); sub = {kn: np.linalg.solve(D, m@D) for kn, m in sub.items()}
    # normalise C[0,1] = C[1,0] if possible
    C = sub["C"]
    if abs(C[0,1]) > 1e-9 and abs(C[1,0]) > 1e-9:
        sc = np.sqrt(C[0,1]/C[1,0])
        D = np.diag([sc, 1, 1]); sub = {kn: np.linalg.solve(D, m@D) for kn, m in sub.items()}
    print(f"--- block {bi}: M0 eig {np.round(w0,4)}")
    for kn in ["C", "B", "M0", "M1", "M0c", "M1c"]:
        print(kn); print(sub[kn])
    out[bi] = sub
pickle.dump(out, open(sys.argv[1].replace("red_", "blk_"), "wb"))
