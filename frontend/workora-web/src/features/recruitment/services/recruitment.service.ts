import { api } from '@workora/shared/lib/axios';
import { ApiError, unwrap } from '@workora/shared/lib/api-error';
import type { AxiosResponse } from 'axios';
import type { ApiResponse } from '@workora/shared/types/api';
import type {
  Candidate, CandidateDetail, CandidateInput, CandidateMove, CandidateQuery, FeedbackInput, HireInput, InterviewInput, JobDetail, JobInput,
  JobMove, JobPage, JobQuery, MyInterview, Offer, OfferInput, OfferLetter, OfferLink, OfferMove, OfferQuery, Page,
} from '../types';

const base = '/api/v1/recruitment';
const silent = { silent: true };
type R<T> = ApiResponse<T>;

/** Saves a downloaded file under the name the server gives it; a JSON body is the server's reason it could not. */
async function saveFile(res: AxiosResponse<Blob>, fallbackName: string) {
  if (res.data.type.includes('json')) {
    const body = JSON.parse(await res.data.text()) as ApiResponse<unknown>;
    throw new ApiError(body.message || 'The file could not be made.', res.status);
  }
  const disposition = String(res.headers['content-disposition'] ?? '');
  const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)?.[1] ?? fallbackName;
  const href = URL.createObjectURL(res.data);
  Object.assign(document.createElement('a'), { href, download: decodeURIComponent(name) }).click();
  setTimeout(() => URL.revokeObjectURL(href), 60_000);
}

/** Recruitment of the active company. */
export const recruitmentService = {
  jobs: async (q: JobQuery) => unwrap(await api.get<R<JobPage>>(`${base}/jobs`, { params: q })),
  job: async (id: number) => unwrap(await api.get<R<JobDetail>>(`${base}/jobs/${id}`)),
  createJob: async (v: JobInput) => unwrap(await api.post<R<JobDetail>>(`${base}/jobs`, v, silent)),
  updateJob: async (id: number, v: JobInput) => unwrap(await api.put<R<JobDetail>>(`${base}/jobs/${id}`, v, silent)),
  moveJob: async (id: number, move: JobMove) => unwrap(await api.post<R<JobDetail>>(`${base}/jobs/${id}/${move}`, null, silent)),

  candidates: async (q: CandidateQuery) => unwrap(await api.get<R<Page<Candidate>>>(`${base}/candidates`, { params: q })),
  candidate: async (id: number) => unwrap(await api.get<R<CandidateDetail>>(`${base}/candidates/${id}`)),
  addCandidate: async (jobPostingId: number, v: CandidateInput) =>
    unwrap(await api.post<R<CandidateDetail>>(`${base}/candidates`, { jobPostingId, ...v }, silent)),
  updateCandidate: async (id: number, v: CandidateInput) => unwrap(await api.put<R<CandidateDetail>>(`${base}/candidates/${id}`, v, silent)),
  moveCandidate: async (id: number, move: CandidateMove, reason?: string) =>
    unwrap(await api.post<R<CandidateDetail>>(`${base}/candidates/${id}/${move}`, { reason: reason || null }, silent)),
  addNote: async (id: number, body: string) => unwrap(await api.post<R<CandidateDetail>>(`${base}/candidates/${id}/notes`, { body }, silent)),
  hire: async (id: number, v: HireInput) => unwrap(await api.post<R<CandidateDetail>>(`${base}/candidates/${id}/hire`, v, silent)),

  myInterviews: async () => unwrap(await api.get<R<MyInterview[]>>(`${base}/interviews/me`)),
  schedule: async (candidateId: number, v: InterviewInput) =>
    unwrap(await api.post<R<CandidateDetail>>(`${base}/candidates/${candidateId}/interviews`, v, silent)),
  reschedule: async (id: number, v: InterviewInput) => unwrap(await api.put<R<CandidateDetail>>(`${base}/interviews/${id}`, v, silent)),
  cancelInterview: async (id: number) => unwrap(await api.post<R<CandidateDetail>>(`${base}/interviews/${id}/cancel`, null, silent)),
  feedback: async (id: number, v: FeedbackInput) => unwrap(await api.post<R<CandidateDetail>>(`${base}/interviews/${id}/feedback`, v, silent)),

  offers: async (q: OfferQuery) => unwrap(await api.get<R<Page<Offer>>>(`${base}/offers`, { params: q })),
  draftOffer: async (candidateId: number, v: OfferInput) =>
    unwrap(await api.post<R<CandidateDetail>>(`${base}/candidates/${candidateId}/offers`, v, silent)),
  updateOffer: async (id: number, v: OfferInput) => unwrap(await api.put<R<CandidateDetail>>(`${base}/offers/${id}`, v, silent)),
  /** The offer's letter as a PDF, drafts included (FR-14.1). */
  offerPdf: async (id: number) =>
    saveFile(await api.get<Blob>(`${base}/offers/${id}/pdf`, { responseType: 'blob', silent: true, timeout: 60_000 }), 'offer-letter.pdf'),
  moveOffer: async (id: number, move: OfferMove) => unwrap(await api.post<R<OfferLink>>(`${base}/offers/${id}/${move}`, null, silent)),
};

/** The candidate's offer link: no sign-in, the token travels in the body. */
const anonymous = { silent: true, skipAuthRefresh: true };
export const offerLetterService = {
  view: async (token: string) => unwrap(await api.post<R<OfferLetter>>('/api/v1/offer-letters/view', { token }, anonymous)),
  accept: async (token: string) => unwrap(await api.post<R<OfferLetter>>('/api/v1/offer-letters/accept', { token }, anonymous)),
  decline: async (token: string, reason?: string) =>
    unwrap(await api.post<R<OfferLetter>>('/api/v1/offer-letters/decline', { token, reason: reason || null }, anonymous)),
  /** The letter as a PDF while the link is valid. */
  pdf: async (token: string) =>
    saveFile(await api.post<Blob>('/api/v1/offer-letters/pdf', { token }, { ...anonymous, responseType: 'blob', timeout: 60_000 }), 'offer-letter.pdf'),
};
