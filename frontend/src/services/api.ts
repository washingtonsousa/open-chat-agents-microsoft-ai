import type {
  Agent,
  AguiEvent,
  AgentCreate,
  AgentListResponse,
  ChatHistoryResponse,
  ConsumerApplicationCreate,
  ConsumerApplicationCreated,
  ConsumerApplicationListResponse,
  KbDocument,
  KbDocumentListResponse,
  KnowledgeBase,
  KnowledgeBaseCreate,
  KnowledgeBaseListResponse,
  LoginResponse,
  McpServer,
  McpServerCreate,
  McpServerListResponse,
  Message,
  ModelsResponse,
  Session,
  SessionListResponse,
  CatalogResponse,
  Skill,
  SkillCreate,
  SkillImportPreview,
  SkillListResponse,
  SkillSource,
  SkillSourceListResponse,
  User,
  UserCreate,
  UserListResponse,
} from "@/types";

export const BASE_URL = process.env.NEXT_PUBLIC_API_URL ?? "http://127.0.0.1:8090";
export const API = `${BASE_URL}/api/v1`;
const TOKEN_KEY = "open_chat_agents_token";

export const authStorage = {
  getToken: () => (typeof window === "undefined" ? null : localStorage.getItem(TOKEN_KEY)),
  setToken: (token: string) => localStorage.setItem(TOKEN_KEY, token),
  clearToken: () => localStorage.removeItem(TOKEN_KEY),
};

export function authHeaders(): Record<string, string> {
  const token = authStorage.getToken();
  return token ? { Authorization: `Bearer ${token}` } : {};
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${API}${path}`, {
    headers: { "Content-Type": "application/json", ...authHeaders() },
    ...init,
  });

  if (res.status === 401) {
    authStorage.clearToken();
    if (typeof window !== "undefined") window.location.href = "/login";
    throw new Error("Sessão expirada. Faça login novamente.");
  }

  if (!res.ok) {
    const error = await res.json().catch(() => ({ detail: res.statusText }));
    throw new Error(error.detail ?? "Erro na requisição");
  }
  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}

export const authApi = {
  login: (username: string, password: string) =>
    request<LoginResponse>("/auth/login", {
      method: "POST",
      body: JSON.stringify({ username, password }),
    }),

  changePassword: (currentPassword: string, newPassword: string) =>
    request<void>("/auth/change-password", {
      method: "POST",
      body: JSON.stringify({ current_password: currentPassword, new_password: newPassword }),
    }),

  me: () => request<User>("/auth/me"),
};

export const userApi = {
  create: (payload: UserCreate) =>
    request<User>("/users", { method: "POST", body: JSON.stringify(payload) }),

  list: () => request<UserListResponse>("/users"),

  delete: (id: string) => request<void>(`/users/${id}`, { method: "DELETE" }),
};

export const sessionApi = {
  create: (title = "Nova conversa", agent_id: string | null = null) =>
    request<Session>("/sessions/", {
      method: "POST",
      body: JSON.stringify({ title, agent_id }),
    }),

  list: () => request<SessionListResponse>("/sessions/"),

  delete: (id: string) =>
    request<void>(`/sessions/${id}`, { method: "DELETE" }),
};

export const agentApi = {
  create: (payload: AgentCreate) =>
    request<Agent>("/agents/", {
      method: "POST",
      body: JSON.stringify(payload),
    }),

  update: (id: string, payload: Partial<AgentCreate>) =>
    request<Agent>(`/agents/${id}`, {
      method: "PUT",
      body: JSON.stringify(payload),
    }),

  list: () => request<AgentListResponse>("/agents/"),

  delete: (id: string) =>
    request<void>(`/agents/${id}`, { method: "DELETE" }),
};

export const modelsApi = {
  listOllama: () => request<ModelsResponse>("/models/ollama"),
  listBedrock: () => request<ModelsResponse>("/models/bedrock"),
};

export const knowledgeBaseApi = {
  create: (payload: KnowledgeBaseCreate) =>
    request<KnowledgeBase>("/knowledge-bases", {
      method: "POST",
      body: JSON.stringify(payload),
    }),

  list: () => request<KnowledgeBaseListResponse>("/knowledge-bases"),

  get: (id: string) => request<KnowledgeBase>(`/knowledge-bases/${id}`),

  delete: (id: string) => request<void>(`/knowledge-bases/${id}`, { method: "DELETE" }),

  uploadDocument: async (id: string, file: File): Promise<KbDocument> => {
    const form = new FormData();
    form.append("file", file);
    const res = await fetch(`${API}/knowledge-bases/${id}/documents`, {
      method: "POST",
      headers: { ...authHeaders() },
      body: form,
    });
    if (!res.ok) {
      const error = await res.json().catch(() => ({ detail: res.statusText }));
      throw new Error(error.detail ?? "Erro no upload");
    }
    return res.json() as Promise<KbDocument>;
  },

  listDocuments: (id: string) =>
    request<KbDocumentListResponse>(`/knowledge-bases/${id}/documents`),
};

export const mcpServerApi = {
  create: (payload: McpServerCreate) =>
    request<McpServer>("/mcp-servers", { method: "POST", body: JSON.stringify(payload) }),

  update: (id: string, payload: Partial<McpServerCreate>) =>
    request<McpServer>(`/mcp-servers/${id}`, { method: "PUT", body: JSON.stringify(payload) }),

  list: () => request<McpServerListResponse>("/mcp-servers"),

  get: (id: string) => request<McpServer>(`/mcp-servers/${id}`),

  delete: (id: string) => request<void>(`/mcp-servers/${id}`, { method: "DELETE" }),
};

export const skillApi = {
  create: (payload: SkillCreate) =>
    request<Skill>("/skills", { method: "POST", body: JSON.stringify(payload) }),

  update: (id: string, payload: Partial<SkillCreate>) =>
    request<Skill>(`/skills/${id}`, { method: "PUT", body: JSON.stringify(payload) }),

  list: () => request<SkillListResponse>("/skills"),

  get: (id: string) => request<Skill>(`/skills/${id}`),

  delete: (id: string) => request<void>(`/skills/${id}`, { method: "DELETE" }),

  /** Download goes through fetch + blob (a plain link cannot carry the Authorization header). */
  download: async (id: string, fallbackName: string) => {
    const res = await fetch(`${API}/skills/${id}/download`, { headers: authHeaders() });
    if (!res.ok) throw new Error("Não foi possível baixar a skill.");
    const url = URL.createObjectURL(await res.blob());
    const a = document.createElement("a");
    a.href = url;
    a.download = "SKILL.md";
    a.title = fallbackName;
    a.click();
    URL.revokeObjectURL(url);
  },

  previewImport: (url: string) =>
    request<SkillImportPreview>("/skills/import/preview", { method: "POST", body: JSON.stringify({ url }) }),

  import: (url: string, name?: string) =>
    request<Skill>("/skills/import", { method: "POST", body: JSON.stringify({ url, name: name || undefined }) }),
};

export const skillSourceApi = {
  list: () => request<SkillSourceListResponse>("/skill-sources"),

  create: (repo_url: string, name?: string) =>
    request<SkillSource>("/skill-sources", { method: "POST", body: JSON.stringify({ repo_url, name: name || undefined }) }),

  delete: (id: string) => request<void>(`/skill-sources/${id}`, { method: "DELETE" }),

  skills: (id: string) => request<CatalogResponse>(`/skill-sources/${id}/skills`),
};

export const consumerApplicationApi = {
  create: (payload: ConsumerApplicationCreate) =>
    request<ConsumerApplicationCreated>("/consumer-applications", {
      method: "POST",
      body: JSON.stringify(payload),
    }),

  list: () => request<ConsumerApplicationListResponse>("/consumer-applications"),

  delete: (id: string) => request<void>(`/consumer-applications/${id}`, { method: "DELETE" }),
};

export interface StreamCallbacks {
  onUserMessage: (msg: Message) => void;
  onTextDelta: (messageId: string, delta: string) => void;
  onToolStart: (id: string, name: string) => void;
  onToolArgs: (id: string, delta: string) => void;
  onToolResult: (id: string, content: string) => void;
  onDone: (msg: Message) => void;
  onRunError: (message: string) => void;
}

export interface ChatImageAttachment {
  base64: string;
  contentType: string;
}

function dispatchAguiEvent(evt: AguiEvent, cb: StreamCallbacks) {
  switch (evt.type) {
    case "TEXT_MESSAGE_CONTENT":
      if (evt.messageId && evt.delta) cb.onTextDelta(evt.messageId, evt.delta);
      break;
    case "TOOL_CALL_START":
      if (evt.toolCallId) cb.onToolStart(evt.toolCallId, evt.toolCallName ?? "tool");
      break;
    case "TOOL_CALL_ARGS":
      if (evt.toolCallId && evt.delta) cb.onToolArgs(evt.toolCallId, evt.delta);
      break;
    case "TOOL_CALL_RESULT":
      if (evt.toolCallId) cb.onToolResult(evt.toolCallId, evt.content ?? "");
      break;
    case "RUN_ERROR":
      cb.onRunError(evt.message ?? "Erro durante a resposta.");
      break;
    case "CUSTOM":
      if (evt.name === "user_message_stored") cb.onUserMessage(evt.value as Message);
      else if (evt.name === "assistant_message_stored") cb.onDone(evt.value as Message);
      break;
  }
}

export const chatApi = {
  stream: async (session_id: string, message: string, callbacks: StreamCallbacks, image?: ChatImageAttachment, skillIds?: string[]) => {
    const content = image
      ? [
          { type: "text", text: message },
          { type: "image", source: { type: "data", value: image.base64, mimeType: image.contentType } },
        ]
      : message;

    const res = await fetch(`${API}/chat/agui`, {
      method: "POST",
      headers: { "Content-Type": "application/json", ...authHeaders() },
      body: JSON.stringify({
        threadId: session_id,
        runId: crypto.randomUUID(),
        messages: [{ id: crypto.randomUUID(), role: "user", content }],
        state: {},
        tools: [],
        context: [],
        forwardedProps: skillIds && skillIds.length > 0 ? { skillIds } : {},
      }),
    });

    if (!res.ok || !res.body) {
      const error = await res.json().catch(() => ({ detail: res.statusText }));
      throw new Error(error.detail ?? "Erro no stream");
    }

    const reader = res.body.getReader();
    const decoder = new TextDecoder();
    let buffer = "";

    while (true) {
      const { done, value } = await reader.read();
      if (done) break;

      buffer += decoder.decode(value, { stream: true });
      const blocks = buffer.split("\n\n");
      buffer = blocks.pop() ?? "";

      for (const block of blocks) {
        const data = block
          .split("\n")
          .filter((line) => line.startsWith("data:"))
          .map((line) => line.slice(5).trim())
          .join("");
        if (!data) continue;

        try {
          dispatchAguiEvent(JSON.parse(data) as AguiEvent, callbacks);
        } catch {
          // evento malformado não deve derrubar o stream inteiro
        }
      }
    }
  },

  history: (session_id: string) =>
    request<ChatHistoryResponse>(`/chat/${session_id}/history`),
};
