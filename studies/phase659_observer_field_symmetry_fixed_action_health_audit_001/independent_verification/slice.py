from health import *
for kv in (1,R(3,2),2,3):
    o,iss,sh = health(kv=kv,E=1,ab=-1,c1=R(1,3)); print('a_b=-1 eps=1/3 k',kv,o,iss[:4])
n=0;g=0
for abv in (0,R(1,16),1,16):
    for ev in (R(1,4),1,2,4):
        for kv in (R(1,4),1,8):
            o,iss,sh = health(kv=kv,E=1,ab=abv,c1=ev); n+=1; g+=o
            if not o: print('unhealthy',abv,ev,kv,iss[:3])
            if o and len([1 for s in sh if s[1].real>0])!=5: print('mode count !=5', abv,ev,kv)
print('slice a_r=0, a_b>=0, eps>0: healthy',g,'/',n)
