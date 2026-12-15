import numpy as np, pickle, sys, scipy.linalg as sla
np.set_printoptions(linewidth=250, precision=4, suppress=True)
r = pickle.load(open(sys.argv[1], "rb"))
S = r["S13"]; Si = np.linalg.inv(S); n = S.shape[0]
mats = {k: 2*Si@r[k] for k in ["C", "M0", "M1", "B", "M0c", "M1c"]}
def commutant(ms):
    rows = [np.kron(np.eye(n), m) - np.kron(m.T, np.eye(n)) for m in ms]
    big = np.vstack(rows)
    s = np.linalg.svd(big, compute_uv=False)
    return int((s < 1e-8*s[0]).sum())
print("commutant dim of {C,M0,M1,B} (plain system):", commutant([mats[k] for k in ["C","M0","M1","B"]]))
print("commutant dim of {C,B} (link off):", commutant([mats[k] for k in ["C","B"]]))
print("commutant dim of {C,M0c,M1c,B} (chiral):", commutant([mats[k] for k in ["C","M0c","M1c","B"]]))
# find a commuting element with distinct eigenvalues to split the plain system
rows = [np.kron(np.eye(n), m) - np.kron(m.T, np.eye(n)) for m in [mats[k] for k in ["C","M0","M1","B"]]]
u_, s_, vh = np.linalg.svd(np.vstack(rows))
k = int((s_ < 1e-8*s_[0]).sum())
rng = np.random.default_rng(0)
Q = sum(rng.standard_normal()*vh[-1-i].conj().reshape(n, n).T for i in range(k))
w, U = np.linalg.eig(Q)
print("generic commutant element eigenvalues:", np.round(w, 4))
o = np.argsort(np.round(w.real, 6)+1e-3*np.round(w.imag, 6)); U = U[:, o]; w = w[o]
Ui = np.linalg.inv(U)
blocks = {}
for kname, m in mats.items():
    mm = Ui@m@U
    blocks[kname] = mm
vals = np.round(w, 5); uniq = []
for v in vals:
    if not any(abs(v-x) < 1e-4 for x in uniq): uniq.append(v)
print("blocks:", [(v, int((np.abs(vals-v) < 1e-4).sum())) for v in uniq])
idx = np.where(np.abs(vals-uniq[0]) < 1e-4)[0]
sub = {kname: blocks[kname][np.ix_(idx, idx)] for kname in blocks}
pickle.dump(sub, open(sys.argv[1].replace("red_", "sub_"), "wb"))
m = len(idx)
print("first block size", m)
for kname in ["C","M0","M1","B"]:
    print(kname, "eigs:", np.round(np.linalg.eigvals(sub[kname]), 4))
# relations
C, M0, M1, B = [sub[k] for k in ["C","M0","M1","B"]]
I = np.eye(m)
print("(C+1)^2 eig:", np.round(np.linalg.eigvals((C+I)@(C+I)), 4))
print("B^2 eig:", np.round(np.linalg.eigvals(B@B), 4), " M0^2:", np.round(np.linalg.eigvals(M0@M0), 3), " M1^2:", np.round(np.linalg.eigvals(M1@M1), 3))
for a, b in [("C","B"),("C","M0"),("C","M1"),("B","M0"),("B","M1"),("M0","M1")]:
    X, Y = sub[a] + (I if a == "C" else 0), sub[b]
    print(f"  {a}{'+1' if a=='C' else ''},{b}: ||comm||={np.abs(X@Y-Y@X).max():.3f} ||anticomm||={np.abs(X@Y+Y@X).max():.3f}")
