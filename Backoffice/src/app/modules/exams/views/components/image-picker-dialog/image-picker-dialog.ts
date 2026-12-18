import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, OnInit, ViewChild, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';

import { ImagePickerDialogData } from './image-picker-dialog-data';
import { ExamService } from '../../../services/exam.service';

/** Formatos aceitos pela API (validados também pela assinatura do arquivo). SVG não é aceito. */
const SUPPORTED_IMAGE_TYPES = ['image/png', 'image/jpeg', 'image/webp'];
export const UNSUPPORTED_IMAGE_MESSAGE =
  'Formato não suportado. Envie uma imagem PNG, JPG ou WebP de até 5 MB.';

@Component({
  imports: [CommonModule, ...MATERIAL_MODULES, MatProgressSpinnerModule],
  selector: 'app-image-picker-dialog',
  styleUrl: './image-picker-dialog.css',
  templateUrl: './image-picker-dialog.html',
})
export class ImagePickerDialog implements OnInit {
  private readonly dialogRef = inject(MatDialogRef<ImagePickerDialog>);

  private readonly data = inject<ImagePickerDialogData>(MAT_DIALOG_DATA);

  private readonly examService = inject(ExamService);

  @ViewChild('fileInput')
  private fileInput!: ElementRef<HTMLInputElement>;

  readonly images = signal<string[]>([]);

  readonly selectedUrl = signal<string | null>(null);

  readonly isUploading = signal(false);

  readonly isLoading = signal(false);

  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadImages();
  }

  browseFiles(): void {
    this.fileInput.nativeElement.click();
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;

    const file = input.files?.[0];

    input.value = '';

    if (file) {
      this.uploadFile(file);
    }
  }

  onPaste(event: ClipboardEvent): void {
    const items = event.clipboardData?.items;

    if (!items) {
      return;
    }

    for (const item of items) {
      if (!item.type.startsWith('image/')) {
        continue;
      }

      const file = item.getAsFile();

      if (file) {
        event.preventDefault();
        this.uploadFile(file);
      }

      return;
    }
  }

  select(url: string): void {
    this.selectedUrl.set(url);
  }

  confirm(): void {
    if (!this.selectedUrl()) {
      return;
    }

    this.dialogRef.close(this.selectedUrl());
  }

  cancel(): void {
    this.dialogRef.close();
  }

  private uploadFile(file: File): void {
    if (!SUPPORTED_IMAGE_TYPES.includes(file.type)) {
      this.errorMessage.set(UNSUPPORTED_IMAGE_MESSAGE);
      return;
    }

    this.errorMessage.set(null);
    this.isUploading.set(true);

    this.examService.uploadImage(this.data.publicNoticeId, file).subscribe({
      next: (response) => {
        this.isUploading.set(false);
        this.loadImages(response.fileUrl);
      },
      error: (error: unknown) => {
        this.isUploading.set(false);

        this.errorMessage.set(
          error instanceof HttpErrorResponse && error.status === 400
            ? UNSUPPORTED_IMAGE_MESSAGE
            : 'Não foi possível enviar a imagem. Tente novamente.',
        );
      },
    });
  }

  private loadImages(selectUrl?: string): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.examService.getImagesByPublicNoticeId(this.data.publicNoticeId).subscribe({
      next: (images) => {
        this.isLoading.set(false);
        this.images.set(images);

        if (selectUrl) {
          const fileName = this.getFileName(selectUrl);

          const matchingImage = images.find((image) => this.getFileName(image) === fileName);

          if (matchingImage) {
            this.selectedUrl.set(matchingImage);
          }
        }
      },
      error: () => {
        this.isLoading.set(false);
        this.errorMessage.set('Não foi possível carregar as imagens.');
      },
    });
  }

  private getFileName(url: string): string {
    return new URL(url).pathname.split('/').pop() ?? '';
  }
}
