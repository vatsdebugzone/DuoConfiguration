import React, { useState } from 'react';
import './App.scss';

const apiBase = 'https://localhost:5001/api/auth';

function App() {
  const [username, setUsername] = useState('admin');
  const [password, setPassword] = useState('password');
  const [message, setMessage] = useState('');
  const [authUrl, setAuthUrl] = useState('');
  const [state, setState] = useState('');
  const [code, setCode] = useState('0000');

  const register = async () => {
    const res = await fetch(`${apiBase}/register`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, password }),
    });
    const data = await res.json();
    setMessage(JSON.stringify(data));
  };

  const login = async () => {
    const res = await fetch(`${apiBase}/login`, {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username, password }),
    });
    const data = await res.json();
    if (data.redirectUri) {
      setAuthUrl(data.redirectUri);
      setState(data.state || '');
      setMessage('Primary auth OK, complete MFA.');
    } else if (data.token) {
      setMessage('Login succeeded: ' + data.token);
    } else {
      setMessage(JSON.stringify(data));
    }
  };

  const callback = async () => {
    const res = await fetch(`${apiBase}/callback`, {
      method: 'POST',
      credentials: 'include',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ state, duoCode: code, username }),
    });
    const data = await res.json();
    setMessage(JSON.stringify(data));
  };

  return (
    <div className="app-shell">
      <div className="login-card">
        <h1>Duo Configuration Login</h1>

        <div className="space-y-4">
          <div>
            <label className="block text-sm font-medium text-slate-700">Username</label>
            <input
              className="mt-1 block w-full rounded-lg border border-slate-300 px-4 py-2 focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200"
              value={username}
              onChange={e => setUsername(e.target.value)}
              placeholder="admin"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700">Password</label>
            <input
              type="password"
              className="mt-1 block w-full rounded-lg border border-slate-300 px-4 py-2 focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200"
              value={password}
              onChange={e => setPassword(e.target.value)}
              placeholder="••••••••"
            />
          </div>

          <div className="flex gap-3">
            <button
              onClick={register}
              className="w-1/2 rounded-lg bg-slate-200 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-300"
            >
              Register
            </button>
            <button
              onClick={login}
              className="w-1/2 rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white hover:bg-indigo-700"
            >
              Login
            </button>
          </div>
        </div>

        <div className="mt-6 border-t border-slate-100 pt-4 space-y-4">
          <p className="text-sm font-medium text-slate-600">MFA / Duo Step</p>
          <p className="text-xs text-slate-500 break-all">AuthUrl: {authUrl || 'not initialized'}</p>
          <div className="flex items-center gap-3">
            <input
              className="flex-1 rounded-lg border border-slate-300 px-3 py-2 focus:border-indigo-500 focus:ring-2 focus:ring-indigo-200"
              value={code}
              onChange={e => setCode(e.target.value)}
              placeholder="Duo code"
            />
            <button
              onClick={callback}
              className="rounded-lg bg-emerald-500 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-600"
            >
              Submit
            </button>
          </div>
        </div>

        <div className="mt-5 bg-slate-50 p-3 rounded-lg border border-slate-200 text-xs text-slate-700">
          <p className="font-semibold mb-1">Server response</p>
          <pre className="whitespace-pre-wrap break-words text-xs">{message || 'No messages yet.'}</pre>
        </div>
      </div>
    </div>
  );
}

export default App;
