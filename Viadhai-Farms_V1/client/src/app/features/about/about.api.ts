import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { resolveApiAssetUrl } from '../../core/api-url';
import { apiBaseUrl } from '../../core/auth/auth.service';

export interface AboutContent {
  id: number;
  sectionKey: string;
  title: string;
  body: string;
  imageUrl: string | null;
  displayOrder: number;
  isPublished: boolean;
  createdAt: string;
  updatedAt: string;
}

export interface AboutContentRequest {
  sectionKey: string;
  title: string;
  body: string;
  imageUrl: string | null;
  displayOrder: number;
  isPublished: boolean;
}

@Injectable({ providedIn: 'root' })
export class AboutApi {
  private readonly http = inject(HttpClient);
  private readonly aboutUrl = `${apiBaseUrl}/about`;
  private readonly adminAboutUrl = `${apiBaseUrl}/admin/about`;

  getPublished(): Observable<AboutContent[]> {
    return this.http.get<AboutContent[]>(this.aboutUrl);
  }

  getAll(): Observable<AboutContent[]> {
    return this.http.get<AboutContent[]>(this.adminAboutUrl);
  }

  create(content: AboutContentRequest): Observable<AboutContent> {
    return this.http.post<AboutContent>(this.adminAboutUrl, content);
  }

  update(id: number, content: AboutContentRequest): Observable<AboutContent> {
    return this.http.put<AboutContent>(`${this.adminAboutUrl}/${id}`, content);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.adminAboutUrl}/${id}`);
  }

  resolveImageUrl(imageUrl: string): string {
    return resolveApiAssetUrl(imageUrl);
  }
}
