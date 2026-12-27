import { httpToJson } from "./_api-core.js";

export interface UpdatePersonRequest {
    id: number;
    isAdult: boolean;
    isBebe: boolean;
}

export class ApiPerson {
    static update(request: UpdatePersonRequest): Promise<void> {
        return httpToJson<null>("PUT", "api/person", request).then(() => {
        });
    }
}
