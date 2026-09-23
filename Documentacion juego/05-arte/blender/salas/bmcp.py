import socket, json, sys

HOST, PORT = "127.0.0.1", 9876

def send(payload, timeout=900):
    s = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    s.settimeout(timeout)
    s.connect((HOST, PORT))
    s.sendall(json.dumps(payload).encode("utf-8"))
    chunks = []
    while True:
        try:
            data = s.recv(65536)
        except socket.timeout:
            break
        if not data:
            break
        chunks.append(data)
        try:
            json.loads(b"".join(chunks).decode("utf-8"))
            break
        except Exception:
            continue
    s.close()
    return b"".join(chunks).decode("utf-8")

def code(src, timeout=900):
    return send({"type": "execute_code", "params": {"code": src}}, timeout)

if __name__ == "__main__":
    src = sys.stdin.read()
    print(code(src))
