# A fake OBS WebSocket server (obs-websocket 5 protocol) for testing TibiaTimers' OBS connection.
import asyncio, base64, hashlib, json, sys
import websockets

PW = "s3cret-Pass"
SALT = "lM1GncleQOaCu9lT1yeUZhFYnqhsLLP1G5lAGo3ixaI="
CH = "+IxH4CnCiqpX1rM9scsNynZzbOe4KhDeYcTNS3PDaeY="

def expected():
    secret = base64.b64encode(hashlib.sha256((PW + SALT).encode()).digest()).decode()
    return base64.b64encode(hashlib.sha256((secret + CH).encode()).digest()).decode()

async def handler(ws, *args):
    await ws.send(json.dumps({"op": 0, "d": {"obsWebSocketVersion": "5.5.4", "rpcVersion": 1,
                                             "authentication": {"challenge": CH, "salt": SALT}}}))
    m = json.loads(await ws.recv())
    if m.get("op") != 1 or m["d"].get("authentication") != expected():
        print("mock: wrong auth", flush=True)
        await ws.close(4009, "Authentication failed.")
        return
    await ws.send(json.dumps({"op": 2, "d": {"negotiatedRpcVersion": 1}}))
    print("mock: identified", flush=True)
    async for raw in ws:
        m = json.loads(raw)
        rt = m["d"]["requestType"]
        if rt == "GetRecordStatus":
            data = {"outputActive": True, "outputPaused": False, "outputTimecode": "00:00:12.345", "outputDuration": 12345, "outputBytes": 1}
        else:
            data = {"outputActive": False, "outputReconnecting": False, "outputTimecode": "00:00:00.000", "outputDuration": 0}
        await ws.send(json.dumps({"op": 7, "d": {"requestType": rt, "requestId": m["d"]["requestId"],
                                                 "requestStatus": {"result": True, "code": 100}, "responseData": data}}))

async def main():
    async with websockets.serve(handler, "127.0.0.1", 4455, subprotocols=["obswebsocket.json"]):
        print("mock: listening", flush=True)
        await asyncio.Future()

asyncio.run(main())
