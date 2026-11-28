import axios from 'axios';

export const identityClient = axios.create({
  baseURL: import.meta.env.VITE_IDENTITY_API_URL ?? 'http://localhost:5101/api/v1',
  headers: {
    'Content-Type': 'application/json'
  }
});
