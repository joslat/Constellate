import os, sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from lib2 import *
import lib as _l
_l.OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'brand'); os.makedirs(_l.OUT,exist_ok=True)
def canvas(w,h,bg=True,rx=0):
    _l.o.clear(); a(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}">')
    if bg: rect(0,0,w,h,G,rx=rx)
# ---- the logo: the five marks of the path back to your words, set on an arc that reads as a C
def logo(name,tile=True):
    canvas(512,512,bg=False)
    if tile: rect(8,8,496,496,G,LN,4,112)
    cx,cy,r=266,256,150
    pt=lambda deg:(cx+r*math.cos(math.radians(deg)),cy+r*math.sin(math.radians(deg)))
    pc,pf,ps,pr,py=pt(52),pt(118),pt(180),pt(242),pt(308)
    for (x_,y_,s_,o_) in ((408,84,3.2,0.5),(96,96,2.6,0.35),(424,236,2.4,0.3),(300,432,2.6,0.35),(84,404,2.2,0.3),(300,250,2.2,0.25)): circ(x_,y_,s_,T,op=o_)
    path('M '+' L '.join(f'{x:.1f} {y:.1f}' for (x,y) in (pc,pf,ps,pr,py)),T,9)
    # check: a square with a tick
    x,y=pc; rect(x-23,y-23,46,46,G,GOOD,8,10); path(f'M {x-10.5} {y+0.5} L {x-3} {y+8.5} L {x+11} {y-8.5}',GOOD,8)
    # file: a ring
    x,y=pf; circ(x,y,22,G,T2,8)
    # session: a hexagon in the harness colour
    x,y=ps; poly(hexpts(x,y,46),G,BLUE,9); poly(hexpts(x,y,46),BLUE,'none',0,fo=0.22)
    # rule said by you: a solid diamond with a dot
    x,y=pr; diamond(x,y,36,stroke=T,sw=9,fill=G); circ(x,y,8,T)
    # your words: a ring with a dot
    x,y=py; circ(x,y,24,G,T,9); circ(x,y,8,T)
    end(name)
logo('logo',True); logo('logo-mark',False)
# ---- the language in fourteen marks
def marks():
    W_,H_=1440,640; canvas(W_,H_,rx=18)
    tx(48,62,'A visual language for agent work',24,T,600); tx(48,90,'Fourteen marks. Above a session is what it was given. Below it is what it made. Time runs left to right.',14,T2)
    cw=(W_-96)/5; rh=160; y0=132
    items=[('Session, live','It works, waits or rests'),('Session, ended','Its place on the trail is its order'),('Rule said by you','Its words are yours'),('Assumption','An agent inferred it. Not yet yours'),('Proposal','A rule that waits on you'),
           ('Replaced','No longer the rule'),('Delivery','That session received that rule'),('Old delivery','It still holds a replaced rule'),('File','Something the session wrote'),('Check','A check on the file above it'),
           ('Your words','A turn of yours that a rule came from'),('Path','From a check back to your words'),('Gauge','Used before, by this session, and left'),('Heart','A limit reset you hold, or none'),('Colour','Amber needs your eye. White is yours')]
    for i,(n_,d_) in enumerate(items):
        c=i%5; r_=i//5; x=48+c*cw; y=y0+r_*rh; gx=x+62; gy=y+52
        rect(x,y,cw-16,rh-16,P,LN,1,12)
        if i==0: agent(gx,gy,'CP','work','',r=20,name=False)
        elif i==1: poly(hexpts(gx,gy,13),G,BLUE,1.75,0.85); tx(gx,gy+3.5,'CP',8,T2,700,'middle')
        elif i==2: diamond(gx,gy,15,stroke=T,sw=2,fill=G); circ(gx,gy,3.2,T)
        elif i==3: diamond(gx,gy,15,stroke=T2,sw=1.5,fill=G,dash='4 3')
        elif i==4: diamond(gx,gy,15,stroke=WARN,sw=1.75,fill=G,dash='4 3')
        elif i==5: diamond(gx-18,gy,15,stroke=T3,sw=1.5,fill=G,dash='4 3'); tx(gx+6,gy+5,'R1',14,T2,600,deco='line-through')
        elif i==6: gx+=22; gy+=4; line(gx-30,gy-22,gx+30,gy+22,T3,1.5); diamond(gx-34,gy-25,8,stroke=T,sw=1.5,fill=G); poly(hexpts(gx+36,gy+26,9),G,BLUE,1.5); plabel(gx+6,gy-12,'ctx-01','#9299ab','start',bg=P)
        elif i==7: gx+=22; gy+=4; line(gx-30,gy-22,gx+30,gy+22,WARN,1.75,'5 4'); diamond(gx-34,gy-25,8,stroke=T3,sw=1.5,fill=G,dash='3 2.5'); poly(hexpts(gx+36,gy+26,9),G,BLUE,1.5)
        elif i==8: line(gx,gy-30,gx,gy-10,E,1.25); circ(gx,gy,9,G,T2,1.75); mono(gx+18,gy+4,'File.cs@2',11,T2)
        elif i==9: chk(gx-22,gy,True); chk(gx+10,gy,False); chk(gx+42,gy,False,run=True)
        elif i==10: you(gx,gy,r=11)
        elif i==11: line(gx-36,gy+20,gx-8,gy-6,T,2.25); line(gx-8,gy-6,gx+38,gy-18,T,2.25); circ(gx-36,gy+20,4,T); circ(gx+38,gy-18,4,T)
        elif i==12: budget(gx-40,gy-3,120,48,14,BLUE,h=7)
        elif i==13: hearts(gx-44,gy,2,ORANGE,slots=4,s=7,num=True,size=15)
        else:
            circ(gx-30,gy,9,WARN,op=0.95); circ(gx-4,gy,9,T); circ(gx+22,gy,9,BLUE); circ(gx+48,gy,9,ORANGE); circ(gx+74,gy,9,AQUA)
        tx(x+20,y+rh-52,n_,15,T,600); tx(x+20,y+rh-32,d_,12.5,T2)
    end('marks')
marks()
# ---- how it works
def box(x,y,w,h,title,lines_,hot=False,fill=P):
    rect(x,y,w,h,fill,T if hot else LS,1.75 if hot else 1,10); tx(x+18,y+30,title,15,T,600)
    for i,l in enumerate(lines_): tx(x+18,y+52+19*i,l,12.5,T2)
def how():
    W_,H_=1440,680; canvas(W_,H_,rx=18)
    tx(48,62,'How it works',24,T,600); tx(48,90,'One process is the only writer. The store runs beside it. Every session reaches the mind through the same tools.',14,T2)
    # harnesses
    hx=[(48,'CP','GitHub Copilot','first: the whole loop'),(48,'CC','Claude Code','week 3: tools and hooks'),(48,'CX','Codex','week 3: tools')]
    for i,(x,m,n_,d_) in enumerate(hx):
        y=150+i*96; rect(x,y,270,76,P,LS,1,10); poly(hexpts(x+38,y+38,17),HUE[m],HUE[m],2,1,0.2); tx(x+38,y+42,m,10,T,700,'middle'); tx(x+70,y+33,n_,15,T,600); tx(x+70,y+54,d_,12.5,T2)
        arrow(318,y+38,382,y+38 if i==1 else (236 if i==0 else 236+0),T3,1.5) if i==1 else None
    path('M 318 188 H 350 V 284',T3,1.5); path('M 318 380 H 350 V 284',T3,1.5); arrow(350,284,384,284,T3,1.5)
    # the process
    rect(388,134,1004,300,'none',LS,1,14,dash='6 5'); cap(410,160,'Constellate  ·  one desktop process, .NET 10')
    box(410,178,300,150,'Recorders',['The Agent Host in VS Code, or hooks.','A Git watcher for files.','Everything observed becomes one','kind of event.'])
    box(740,178,300,150,'Mind host',['Tools: read_decision, list_decisions,','read_evidence, propose_revision.','You approve in the composer.','The only writer.'],hot=True)
    box(1070,178,300,150,'Observatory',['Avalonia and SkiaSharp.','Workspace now, Timeline, Memory,','Presence. Draws every event and','replays the story.'])
    arrow(710,253,738,253,T3,1.5); arrow(1040,253,1068,253,T3,1.5)
    rect(410,348,960,62,R,LN,1,10); tx(430,374,'Neo4j driver for .NET',14,T,600); tx(430,395,'Every read and write goes over Bolt, as Cypher with parameters. AgentMemory 2.3.1 uses the same connection for search and recall.',12.5,T2)
    # the store
    arrow(890,434,890,474,T,1.75); mono(904,459,'Bolt, on this machine only',11.5,T2)
    rect(388,476,1004,56,PR,LS,1,12); mono(410,510,'relate serve',14,T); tx(410+tw('relate serve',14,400,'m')+18,510,'a child process that Constellate starts: the Relate engine by Neo4j, holding the working store open',13,T2)
    for i,(n_,d_) in enumerate([('Shared mind','.mind/ in the repository, as Markdown. Rules as you approved them, reviewed in pull requests'),('Working store','.relate/ in the repository, never in Git. The ledger, and the memory index beside it'),('Snapshot','One .rl file. The replay that needs no key, and the store a judge can open')]):
        x=388+i*352; rect(x,556,300,100,P,T if i==1 else LS,1.5 if i==1 else 1,10); tx(x+18,585,n_,15,T,600)
        for j,l in enumerate(wrap(d_,264,12.5)): tx(x+18,607+18*j,l,12.5,T2)
    line(890,532,890,556,T,1.75)
    arrow(740,606,690,606,T3,1.5); mono(715,596,'writes',10.5,T2,'middle'); arrow(1040,606,1090,606,T3,1.5); mono(1066,596,'clone',10.5,T2,'middle')
    end('how-it-works')
how()
print('brand done')
