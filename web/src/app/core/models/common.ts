export interface Page<T> {
  items: T[];
  total: number;
}

export type Suspicion = 'Low' | 'Medium' | 'High';

export interface TrustFlag {
  code: string;
  label: string;
  detail: string;
}
