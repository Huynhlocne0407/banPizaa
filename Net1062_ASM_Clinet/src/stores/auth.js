// src/stores/auth.js
import { reactive, computed } from 'vue';

const initializeAuth = () => {
  const token = localStorage.getItem('authToken');
  const user = JSON.parse(localStorage.getItem('currentUser') || 'null');
  return { token, user };
};

export const authState = reactive(initializeAuth());

export const authActions = {
  setLogin(newToken, newUser) {
    authState.token = newToken;
    authState.user = newUser;

    localStorage.setItem('authToken', newToken);
    localStorage.setItem('currentUser', JSON.stringify(newUser));
  },

  setLogout() {
    authState.token = null;
    authState.user = null;

    localStorage.removeItem('authToken');
    localStorage.removeItem('currentUser');
  }
};

export const authGetters = {
  token: computed(() => authState.token),
  isAuthenticated: computed(() => !!authState.token),
  user: computed(() => authState.user),
  userId: computed(() => authState.user?.id || null),
  userRole: computed(() => authState.user?.role || null),
  userName: computed(() => {
    if (!authState.user) return 'Khách';
    const name = authState.user.fullName || authState.user.email;
    return authState.user.role === 'Admin' ? `Admin (${name})` : `User (${name})`;
  }),
};
