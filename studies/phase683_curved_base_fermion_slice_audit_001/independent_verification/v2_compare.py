# Compare my reduced 12-dim systems with the study's displayed 3x3 blocks via a simultaneous intertwiner.
import numpy as np, scipy.linalg as sla, sys
r3=np.sqrt(3)
def claimed(cs):
    out=[]
    for sg in (1,1,-1,-1):
        if cs==-1:
            K=np.array([[0,r3,0],[-r3,0,0],[0,0,0]],dtype=complex)
            M0=sg*np.diag([99,-105,105]).astype(complex); M1=sg*np.diag([132,-120,120]).astype(complex)
            B=np.array([[0,0,0],[0,0,2],[0,-2,0]],dtype=complex)
        else:
            K=1j*np.array([[0,0,r3],[0,0,0],[r3,0,0]],dtype=complex)
            M0=1j*sg*np.diag([99,105,-105]).astype(complex); M1=1j*sg*np.diag([132,120,-120]).astype(complex)
            B=1j*np.array([[0,0,0],[0,0,2],[0,2,0]],dtype=complex)
        out.append((K,M0,M1,B))
    return [sla.block_diag(*[o[k] for o in out]) for k in range(4)]
def intertw(mine,theirs):
    n=12; rows=[]
    for a,b in zip(mine,theirs):   # X a = b X
        rows.append(np.kron(np.eye(n),a.T)-np.kron(b,np.eye(n)))
    ns=sla.null_space(np.vstack(rows),rcond=1e-8)
    return ns
def load(tag):
    d=np.load(f"red_{tag}.npz"); return [d['K'],d['M0'],d['M1'],d['B']],d
rng=np.random.default_rng(1)
for tag,cs in [("cs1_e1_og1_h4",1),("cs-1_e1_og1_h4",-1),("cs1_e-1_og1_h4",1),("cs-1_e-1_og1_h4",-1)]:
    mine,_=load(tag); th=claimed(cs)
    ns=intertw(mine,th); k=ns.shape[1]
    if k:
        X=(ns@rng.normal(size=k)).reshape(12,12); c=np.linalg.cond(X)
        res=max(abs(X@a-b@X).max() for a,b in zip(mine,th))/abs(X).max()
    else: c=res=None
    # B sign flipped variant (sqrt u sign irrelevance)
    th2=[th[0],th[1],th[2],-th[3]]; k2=intertw(mine,th2).shape[1]
    print(tag,"intertwiner space dim",k,"cond",c,"res",res,"| with B->-B dim",k2)
# cs=-1 on g  versus cs=+1 on -g ; versus cs=+1 with eps -> i eps
a,_=load("cs-1_e1_og1_h4"); b,_=load("cs1_e1_og-1_h4"); c,_=load("cs1_e1_og1_h4")
print("cs=-1,g  ~ cs=+1,-g :",intertw(a,b).shape[1], " with M->-M:",intertw(a,[b[0],-b[1],-b[2],b[3]]).shape[1])
print("cs=-1,g  ~ cs=+1,g with eps->i eps :",intertw(a,[c[0],1j*c[1],1j*c[2],c[3]]).shape[1], " eps->-i eps:",intertw(a,[c[0],-1j*c[1],-1j*c[2],c[3]]).shape[1])
print("cs=-1,g  ~ cs=+1,g (same real eps) :",intertw(a,c).shape[1])
