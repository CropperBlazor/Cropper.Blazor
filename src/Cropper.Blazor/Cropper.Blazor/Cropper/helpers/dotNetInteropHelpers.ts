import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import { BACKGROUND_TASK_DELAY_MS } from "../constants/cropperProtocolConstants";

export interface DotNetMethodInvoker<TMethodName extends string = string> {
  invokeMethodAsync: (methodName: TMethodName, ...args: unknown[]) => Promise<unknown>;
}

export function getErrorMessage(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}

export async function safeInvokeError<T, K extends keyof T & string>(
  receiverRef: DotNetTypes.Global.DotNetObjectReference<T>,
  methodName: K,
  error: unknown,
): Promise<void> {
  try {
    await receiverRef.invokeMethodAsync(methodName, getErrorMessage(error));
  } catch {
    // Receiver may already be disposed or the Blazor circuit disconnected.
  }
}

export function safeInvokeDotNetAsync<TMethodName extends string>(
  receiverRef: DotNetMethodInvoker<TMethodName>,
  methodName: TMethodName,
  ...args: unknown[]
): void {
  void Promise.resolve(receiverRef.invokeMethodAsync(methodName, ...args)).catch(() => {
    // Receiver may already be disposed or the Blazor circuit disconnected.
  });
}

export function scheduleMacrotask(
  task: () => void | Promise<void>,
  delayMs = BACKGROUND_TASK_DELAY_MS,
): ReturnType<typeof setTimeout> {
  return setTimeout(() => {
    void task();
  }, delayMs);
}
