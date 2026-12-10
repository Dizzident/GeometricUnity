from chars import *
from itertools import permutations
# so(10) weights (doubled) h0..h4; su(3) on 0,1,2 (roots e_i-e_j), su(2) on 3,4 (root e3-e4), n=6Y = 2(h0+h1+h2)-3(h3+h4) (undoubled)
def smdec(chi):
    c=Counter()
    for w,m in chi.items():
        s=w[0]+w[1]+w[2]
        key=(w[0]-w[1],w[1]-w[2],w[3]-w[4], (2*s-3*(w[3]+w[4])))   # Dynkin doubled, n doubled
        c[key]+=m
    # Dynkin labels a=(h0-h1), b=(h1-h2) undoubled => divide by 2
    c=Counter({(k[0]//2,k[1]//2,k[2]//2,k[3]//2):m for k,m in c.items()})
    res={}
    def refl(lam):  # A2 Weyl group on Dynkin labels shifted by rho, with signs
        a,b=lam[0]+1,lam[1]+1
        for (x,y,s) in ((a,b,1),(-a,a+b,-1),(a+b,-b,-1),(b,-a-b,1),(-a-b,a,1),(-b,-a,-1)):
            yield x-1,y-1,s
    for lam in c:
        if lam[0]<0 or lam[1]<0 or lam[2]<0: continue
        t=0
        for x,y,s in refl(lam):
            t+=s*(c.get((x,y,lam[2],lam[3]),0)-c.get((x,y,-lam[2]-2,lam[3]),0))
        if t: res[lam]=t
    return res
def d3(a,b): return (a+1)*(b+1)*(a+b+2)//2
S16=spinor(5,0); S16b=spinor(5,1); V=vector(5)
f=smdec(S16); print("16:",{k:v for k,v in f.items()}, "dims", sum(d3(k[0],k[1])*(k[2]+1)*v for k,v in f.items()))
ten16b=tensor(V,S16b)
Z=Counter(ten16b); Z.subtract(S16); Z=+Z   # 144bar character = 10x16bar - 16
assert sum(Z.values())==144
z=smdec(Z); print("144bar SM irreps:"); tot=0
for k,v in sorted(z.items()): print("  ",v,"x su3",(k[0],k[1]),"dim",d3(k[0],k[1]),"su2 dim",k[2]+1,"n",k[3]); tot+=v*d3(k[0],k[1])*(k[2]+1)
print("total",tot)
conj=lambda k:(k[1],k[0],k[2],-k[3])
print("net index (rep minus conjugate) in 144bar, for the reps of the 16:")
for k in f: print("  ",k, z.get(k,0)-z.get(conj(k),0))
vl=sum(min(v,z.get(conj(k),0))*d3(k[0],k[1])*(k[2]+1) if k!=conj(k) else v*d3(k[0],k[1])*(k[2]+1) for k,v in z.items())
print("vector-like states",vl,"chiral",144-vl)
