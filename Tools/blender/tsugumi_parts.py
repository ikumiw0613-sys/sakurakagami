"""つぐみの新しい姿を、部品に切り分ける(tsugumi_model.py が使う)。
髪・肌・羽織がひとつながりの面なので、色と折れ目をたよりに分け、袖と身ごろは谷に沿っていちばん短く切れる所で分ける"""
import heapq
from collections import deque
import numpy as np
def dijk(n,adj,seeds):
    d=np.full(n,1e9); lab=np.full(n,-1); h=[]
    for l,s in enumerate(seeds):
        for i in s: d[i]=0; lab[i]=l; h.append((0,i))
    heapq.heapify(h)
    while h:
        a,i=heapq.heappop(h)
        if a>d[i]: continue
        for j,c in adj[i]:
            b=a+c
            if b<d[j]: d[j]=b; lab[j]=lab[i]; heapq.heappush(h,(b,j))
    return d,lab
def labels(P,F,isl,col,area,comp):
    """面の種類: 0髪 1肌(顔・首) 2羽織の身ごろ 3左袖 4右袖 5襟もと(白・紺) ほかの部品は 10+comp"""
    n=len(F); C=P[F].mean(1); a,b,c=P[F[:,0]],P[F[:,1]],P[F[:,2]]; N=np.cross(b-a,c-a); N/=np.maximum(1e-12,np.linalg.norm(N,axis=1))[:,None]
    k=isl.max()+1; ic=np.stack([np.bincount(isl,col[:,i]*area,k)/np.maximum(1e-12,np.bincount(isl,area,k)) for i in range(3)],1)[isl]; q=.5*ic+.5*col
    ed={}; adj=[[] for _ in range(n)]
    for f in range(n):
        for i in range(3):
            e=tuple(sorted((F[f][i],F[f][(i+1)%3]))); ed.setdefault(e,[]).append(f)
    for e,fs in ed.items():
        for i in range(len(fs)):
            for j in range(i):
                f,g=fs[i],fs[j]; d=C[g]-C[f]; L=np.linalg.norm(d); conc=max(0,(N[f]@d-N[g]@d)/max(L,1e-9)); w=L*1.0+.25*np.abs(q[f]-q[g]).sum()**1.5+.10*conc**2; adj[f].append((g,w)); adj[g].append((f,w))
    r,g,b=q.T; x,y,z=C.T; m=comp==0; s=q.max(1)-q.min(1)
    hair=m&((b-r>.13)&(b>.62)|(b-r>.10)&(z>.80)&(b>.6)|(y>.16)|(z>.90)&(b>r))
    skin=m&(z>.765)&(z<.90)&(r>b+.06)&(np.abs(x)<.055)&(y<-.06)
    coat=m&(z<.70)&(np.abs(x)<.10)&(r>.55)&(b-r<.08)&(y<.17)&~hair
    slv=[m&(sg*x>.165+0*z)&(z<.60)&(z>.40)&(b-r<.08)&(y<.16)&~hair for sg in(1,-1)]
    d,lab=dijk(n,adj,[np.nonzero(v)[0] for v in(hair,skin,coat,*slv)])
    lab=np.where(m,lab,10+comp); return lab,adj,C,N,q
def mincut(n,edges,S,T):
    """edges: (i,j,容量)。S 側に残る点を返す"""
    g=[[] for _ in range(n+2)]; to=[];cap=[]
    def add(a,b,c,d): g[a].append(len(to));to.append(b);cap.append(c); g[b].append(len(to));to.append(a);cap.append(d)
    for i,j,c in edges: add(i,j,c,c)
    for i in S: add(n,i,1e9,0)
    for i in T: add(i,n+1,1e9,0)
    while True:
        lv=[-1]*(n+2); lv[n]=0; q=deque([n])
        while q:
            u=q.popleft()
            for e in g[u]:
                if cap[e]>1e-12 and lv[to[e]]<0: lv[to[e]]=lv[u]+1; q.append(to[e])
        if lv[n+1]<0: return np.array([l>=0 for l in lv[:n]])
        it=[0]*(n+2)
        while True:
            path=[];u=n
            while u!=n+1:
                while it[u]<len(g[u]):
                    e=g[u][it[u]]
                    if cap[e]>1e-12 and lv[to[e]]==lv[u]+1: break
                    it[u]+=1
                else:
                    if not path: break
                    e=path.pop(); u=to[e^1]; it[u]+=1; continue
                path.append(e); u=to[e]
            if u!=n+1: break
            f=min(cap[e] for e in path)
            for e in path: cap[e]-=f; cap[e^1]+=f
def biggest(m,nb):
    g={i:i for i in np.nonzero(m)[0]}
    def f(i):
        while g[i]!=i: g[i]=g[g[i]]; i=g[i]
        return i
    for a,b,_ in nb:
        if m[a] and m[b]: g[f(a)]=f(b)
    r=np.array([f(i) for i in np.nonzero(m)[0]]); v,c=np.unique(r,return_counts=True); o=np.zeros_like(m); o[np.nonzero(m)[0][r==v[c.argmax()]]]=True; return o
def refine(P,F,lab,C,N,q):
    """はぐれた髪を髪へ戻し、羽織を 身ごろ・左右の袖・袖の中(紺) に切り分ける。切り口の長さがいちばん短い所で分ける"""
    n=len(F); ed={}
    for f in range(n):
        for i in range(3): ed.setdefault(tuple(sorted((F[f][i],F[f][(i+1)%3]))),[]).append(f)
    nb=[(fs[i],fs[j],np.linalg.norm(P[e[0]]-P[e[1]])) for e,fs in ed.items() for i in range(len(fs)) for j in range(i)]
    # 種類ごとの、つながったかたまり
    adj=[[] for _ in range(n)]
    for a,b,_ in nb:
        if (lab[a] in(2,3,4))==(lab[b] in(2,3,4)) and (lab[a]==0)==(lab[b]==0): adj[a].append(b);adj[b].append(a)
    g=np.full(n,-1);k=0
    for f in range(n):
        if g[f]>=0: continue
        st=[f];g[f]=k
        while st:
            x=st.pop()
            for y in adj[x]:
                if g[y]<0:g[y]=k;st.append(y)
        k+=1
    cnt=np.bincount(g); lab=lab.copy()
    for i in range(k):
        m=g==i; l=lab[m][0]; c=C[m].mean(0)
        if l in(2,3,4) and cnt[i]<200: lab[m]=5 if abs(c[0])>.15 and c[2]<.56 and c[1]<-.04 else 0; print('髪へ戻す',cnt[i],c.round(3))
        if l==0 and c[2]<.6 and abs(c[0])>.15 and c[1]<.05: lab[m]=5; print('袖の中',cnt[i],c.round(3))
    robe=np.isin(lab,(1,2,3,4)); x,y,z=C.T; out=lab.copy(); out[np.isin(lab,(3,4))]=2
    for sg,l in((1,3),(-1,4)):
        ax=np.interp(z,[.24,.518,.610,.744,.80],[.22,.206,.155,.098,.075]); d=sg*x-ax   # 腕の芯より外が正
        k=np.clip((.72-z)/.16,0,1); S=np.nonzero(robe&(d>-.004-.032*k)&(z<.712))[0]; T=np.nonzero(robe&((d<-.018-.072*k)|(z>.775)))[0]; S=np.setdiff1d(S,T); E=[]
        for a,b_,L in nb:
            if robe[a] and robe[b_]: v=C[b_]-C[a]; con=(N[a]@v-N[b_]@v)/max(1e-9,np.linalg.norm(v)); E.append((a,b_,L*(.04+np.exp(-3.5*max(0,con)))))
        s=biggest(mincut(n,E,S,T)&robe,nb); out[s]=l; print('袖',l,s.sum())
    return out,nb
def group(n, pairs):
    g=list(range(n))
    def f(i):
        while g[i]!=i: g[i]=g[g[i]]; i=g[i]
        return i
    for a,b in pairs: g[f(a)]=f(b)
    return np.array([f(i) for i in range(n)])
def split(P, F, UV, TEX):
    """面ごとの (種類, つながりの番号)。種類は labels と同じ"""
    v=group(len(P),[(f[i],f[i+1]) for f in F for i in(0,1)]); u,inv,cnt=np.unique(v,return_inverse=True,return_counts=True); rank=np.empty(len(u),int); rank[np.argsort(-cnt,kind='stable')]=range(len(u)); comp=rank[inv][F[:,0]]
    ed={}
    for f in range(len(F)):
        for i in range(3): a,b=F[f][i],F[f][(i+1)%3]; ed.setdefault((min(a,b),max(a,b)),[]).append((f,i if a<b else (i+1)%3,(i+1)%3 if a<b else i))
    same=[(x[0],y[0]) for L in ed.values() for k,x in enumerate(L) for y in L[:k] if np.abs(UV[x[0],x[1]]-UV[y[0],y[1]]).max()<2e-5 and np.abs(UV[x[0],x[2]]-UV[y[0],y[2]]).max()<2e-5]
    isl=np.unique(group(len(F),same),return_inverse=True)[1]; W=TEX.shape[0]; bw=np.random.default_rng(1).dirichlet((1,1,1),24)
    q=(np.einsum('kc,fcd->fkd',bw,UV)*W).astype(int)%W; col=np.median(TEX[q[...,1],q[...,0]],1); area=np.linalg.norm(np.cross(P[F[:,1]]-P[F[:,0]],P[F[:,2]]-P[F[:,0]]),axis=1)/2
    lab,_,C,N,c=labels(P,F,isl,col,area,comp); lab,_=refine(P,F,lab,C,N,c); return lab,comp
