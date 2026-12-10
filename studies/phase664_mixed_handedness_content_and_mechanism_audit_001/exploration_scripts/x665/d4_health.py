from d4_c1c2 import *
print("== H1: C2 model: zeta- = -RS14 (gauge-type), zeta+ traceless with the unique 14D word, 14D mass pairing, kap=+1, mu=4, nu free")
show("M2 14D n2=0",M2(1,0,4,1,'14D'))
show("M2 14D n2=2/3",M2(1,R(2,3),4,1,'14D'),verbose=False)
show("M2 14D n2=2/3 k=5 mu=12",M2(1,R(2,3),12,1,'14D'),kval=5,verbose=False)
show("M2 14D, nu kinetic sign flipped (control: must fail)",M2(-1,0,4,1,'14D'),verbose=False)
show("M2 14D kap=-1 (control: other sign of the trace mass)",M2(1,0,4,-1,'14D'),verbose=False)
print("== H2: C1 14D-covariant family (c1=-1; c2, c4), shift on zeta+, kap=+1, mu=4")
def c4curve(c2): return -(39*c2**2-6*c2+3)/sp.Integer(36)
for c2v in (1,0,R(1,2),-1,2,R(1,13)):
    c=show(f"on curve c2={c2v}, c4={c4curve(sp.Integer(c2v) if isinstance(c2v,int) else c2v)}",M1(c2v,c4curve(sp.Rational(c2v)),1,0,0,4,1),verbose=(c2v in (1,0)))
print("  off the curve: extra pole at u = mu^2 (7c2+49c4+3)/(39c2^2-6c2+36c4+3)")
for c2v,c4v in ((0,0),(1,-R(1,2)),(1,-2),(0,-1),(0,1),(R(1,2),-1),(2,-3),(1,-R(9,10)),(1,-R(11,10))):
    A=39*sp.Rational(c2v)**2-6*c2v+36*c4v+3; Bq=7*c2v+49*c4v+3
    c=show(f"c2={c2v} c4={c4v} (A={A}, ratio={Bq/A if A!=0 else 'inf'})",M1(c2v,c4v,1,0,0,4,1),verbose=False)
    print("        hel1/2:",[d[3] for d in c['desc'] if d[0]=='1/2'])
print("== H3: C2 model with general 4D kinetic on traceless zeta+ (-1,bL,alL), kap=+1: tuned alL=bL/2+1/24 and untuned")
for bLv,alLv in ((R(1,2),R(1,2)*R(1,2)+R(1,24)),(-R(1,2),-R(1,4)+R(1,24)),(1,R(1,2)+R(1,24)),(-R(1,2),R(9,40)),(-R(1,2),1),(-R(1,2),-1),(R(1,2),-R(3,8)),(R(1,2),1)):
    c=show(f"bL={bLv} alL={alLv} (120alL-60bL-5={120*alLv-60*bLv-5})",M2(1,0,4,1,(-1,bLv,alLv)),verbose=False)
    print("        hel1/2:",[d[3] for d in c['desc'] if d[0]=='1/2'])
