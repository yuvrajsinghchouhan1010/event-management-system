import React, { createContext, useContext, useState } from 'react';
import {
  clearAuthSession,
  getStoredToken,
  getStoredUser,
  saveAuthSession
} from './api';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => (getStoredToken() ? getStoredUser() : null));

  const loginWithResponse = (authResponse) => {
    saveAuthSession(authResponse);
    setUser(authResponse.user);
  };

  const logout = () => {
    clearAuthSession();
    setUser(null);
  };

  return (
    <AuthContext.Provider value={{ user, loginWithResponse, logout }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  return useContext(AuthContext);
}
