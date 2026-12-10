from model import *
import numpy as np
# choose B: Lorentz x Q invariant, B gamma^mu symmetric, B gamma^0 definite
cands={"C":C0,"C.g5":C0@g5,"C.Gi":C0@Gi,"C.Om":C0@Om}
for nm,B in cands.items():
    sym=all(((B@Gu[m]).T==B@Gu[m]).all() for m in range(4))
    ev=np.linalg.eigvalsh((B@Gu[0]).astype(float)) if sym else None
    print(nm,"B g^mu symmetric:",sym,"eig of B g^0:",None if ev is None else sorted(set(np.round(ev,6))))
