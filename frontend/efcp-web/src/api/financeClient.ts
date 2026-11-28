import axios from 'axios';

export const financeClient = axios.create({
  baseURL: import.meta.env.VITE_FINANCE_API_URL ?? 'http://localhost:5102/api/v1',
  headers: {
    'Content-Type': 'application/json'
  }
});
