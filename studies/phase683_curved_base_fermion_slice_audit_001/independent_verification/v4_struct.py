import numpy as np, scipy.linalg as sla
from v2_compare import claimed, intertw
np.set_printoptions(linewidth=220, precision=4, suppress=True)
for tag,cs in [("cs-1_e1_og1_h4",-1),("cs1_e1_og1_h4",1)]:
    d=np.load(f"red_{tag}.npz"); mine=[d['K'],d['M0'],d['M1'],d['B']]; th=claimed(cs)
    ns=intertw(mine,th); rng=np.random.default_rng(3)
    X=(ns@rng.normal(size=ns.shape[1])).reshape(12,12); Xi=np.linalg.inv(X)
    print("=====",tag)
    for nm in ['MH','M9','MT','J_rot_tr','J_spin_tr']:
        T=X@d[nm]@Xi
        offblock=max(abs(T[3*i:3*i+3,3*j:3*j+3]).max() for i in range(4) for j in range(4) if i!=j)
        print(nm,"in claimed basis; max off-block (between the 4 copies; same-type copies may mix):",round(offblock,6))
        print(np.round(T[:3,:3],5)); 
        print(" diag of all four blocks:",np.round(np.diag(T),4))
    # eigenvalues of K + delta*J
    for nm in ['J_rot_tr','J_spin_tr']:
        for dl in [0.01,0.1]:
            ev=np.linalg.eigvals(d['K']+dl*d[nm]); print(nm,"delta",dl,"eig(K+delta J):",np.round(np.sort_complex(ev),5))
