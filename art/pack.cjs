(async function(){
const {decode,blocks,W,H,base}=require('./codec.cjs'),sharp=require('sharp'),fs=require('fs'),z=require('zlib')
let pix=await sharp(base+'controller.png').resize(1980,976,{fit:'fill'}).extend({left:34,right:34,top:24,bottom:24,background:'#00000000'}).ensureAlpha().raw().toBuffer()
const step=Number(process.argv[2]||7)
for(let i=0;i<pix.length;i+=4){
const q=v=>Math.min(255,Math.round(v/step)*step)
pix[i+3]=q(pix[i+3])
let gray=Math.max(pix[i],pix[i+1],pix[i+2])-Math.min(pix[i],pix[i+1],pix[i+2])<12
let g=q(pix[i+1])
for(let j=i;j<i+3;j++)pix[j]=!pix[i+3]?0:gray?g:q(pix[j])
}
const out=Buffer.alloc(W*H),px=new Uint8Array(64),ids=new Uint8Array(16)
function dot(i,j){let d=0;for(let c=0;c<4;c++)d+=(px[i+c]-px[j+c])**2;return d}
function far(i){let max=-1,j=0;for(let k=0;k<64;k+=4){let d=dot(i,k);if(d>max){max=d;j=k}}return j}
blocks((off,start)=>{
for(let k=0;k<4;k++)pix.copy(px,k*16,start+4*k*W,start+4*k*W+16)
let a=far(0),b=far(a),dist=dot(a,b)||1
for(let k=0;k<16;k++){let t=0;for(let c=0;c<4;c++)t+=(px[4*k+c]-px[a+c])*(px[b+c]-px[a+c]);ids[k]=Math.min(15,Math.max(0,Math.round(15*t/dist)))}
if(ids[0]>=8){[a,b]=[b,a];for(let k=0;k<16;k++)ids[k]=15-ids[k]}
let pos=0;function put(n,v){let j=off+(pos>>3),s=pos%8;out[j]|=v<<s;if(s+n>8)out[j+1]|=v>>(8-s);pos+=n}
put(7,64)
for(let c=0;c<4;c++){put(7,px[a+c]>>1);put(7,px[b+c]>>1)}
put(1,px[a+3]&1);put(1,px[b+3]&1)
for(let k=0;k<16;k++)put(k?4:3,ids[k])
})
const packed=z.deflateSync(out,{level:9})
console.log("BC7 compressed",packed.length)
if(packed.length>218624)throw Error("Too large for the original slot")
fs.writeFileSync(base+'controller.zlib',packed)
await decode(z.inflateSync(packed)).resize(650,434,{fit:'fill'}).png().toFile(base+'preview.png')
})()
