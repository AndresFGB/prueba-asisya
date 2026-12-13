import { http, LOGIN_URL } from './http';

export interface Credentials {
    userName: string;
    password: string;
}

export async function login(credentials: Credentials) {
    const { data } = await http.post<{ accessToken: string }>(LOGIN_URL, credentials);
    return data.accessToken;
}
