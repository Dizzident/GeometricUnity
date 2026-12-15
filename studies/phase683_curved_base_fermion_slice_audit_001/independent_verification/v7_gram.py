import numpy as np
from v2_compare import claimed, intertw
np.set_printoptions(linewidth=220, precision=5, suppress=True)
for tag,cs in [("cs-1_e1_og1_h4",-1),("cs1_e1_og1_h4",1)]:
    d=np.load(f"red_{tag}.npz"); mine=[d['K'],d['M0'],d['M1'],d['B']]; th=claimed(cs)
    ns=intertw(mine,th); rng=np.random.default_rng(5)
    X=(ns@rng.normal(size=ns.shape[1])).reshape(12,12); Xi=np.linalg.inv(X)
    G=Xi.conj().T@Xi     # Frobenius Gram (my basis orthonormal) expressed in the displayed block coordinates
    print(tag); print(np.round(G[:6,:6]/G[0,0].real,4))
