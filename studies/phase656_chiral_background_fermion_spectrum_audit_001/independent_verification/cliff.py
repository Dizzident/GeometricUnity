import numpy as np, itertools
sx=np.array([[0,1],[1,0]],dtype=np.int64); ep=np.array([[0,1],[-1,0]],dtype=np.int64); sz=np.array([[1,0],[0,-1]],dtype=np.int64); I2=np.eye(2,dtype=np.int64)
def kron(*a):
    r=np.array([[1]],dtype=np.int64)
    for x in a: r=np.kron(r,x)
    return r
def cl(n):
    """real rep of Cl(n,n): returns plus[n], minus[n] gamma lists"""
    P=[];M=[]
    for k in range(n):
        P.append(kron(*([sz]*k+[sx]+[I2]*(n-k-1))))
        M.append(kron(*([sz]*k+[ep]+[I2]*(n-k-1))))
    return P,M
def prod(l):
    r=np.eye(l[0].shape[0],dtype=np.int64)
    for x in l: r=r@x
    return r
if __name__=="__main__":
    for n in range(2,8):
        P,M=cl(n); N=2**n
        Om=prod(P+M); assert (Om@Om==np.eye(N)).all() or (Om@Om==-np.eye(N)).all()
        om2=(Om@Om)[0,0]
        C=prod(M)   # product of the antisymmetric (square -1) gammas
        G=P+M
        for a in range(2*n):
            for b in range(a):
                S=G[a]@G[b]
                assert (S.T@C+C@S==0).all()
        # pairing type
        cross=(Om.T@C@Om==-C).all(); same=(Om.T@C@Om==C).all()
        symC= 'sym' if (C.T==C).all() else ('antisym' if (C.T==-C).all() else '?')
        CO=C@Om
        symCO= 'sym' if (CO.T==CO).all() else ('antisym' if (CO.T==-CO).all() else '?')
        # vector bilinear C Gamma^a symmetry
        v=C@G[0]; symV='sym' if (v.T==v).all() else 'antisym'
        print(f"Cl({n},{n}) D={2*n}: Omega^2={om2}, C pairs {'S+ with S-' if cross else 'S+ with S+' if same else '??'}; C {symC}; C.Omega {symCO}; C.Gamma^a {symV}")
