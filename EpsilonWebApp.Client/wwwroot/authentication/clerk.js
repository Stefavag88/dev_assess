let clerkInitialization;
let unsubscribeFromSessionChanges;
let mountedSignInElement;

export async function initialize(frontendApiUrl, publishableKey, sessionListener) {
    clerkInitialization ??= loadClerk(frontendApiUrl, publishableKey).catch(error => {
        clerkInitialization = undefined;
        throw error;
    });
    const clerk = await clerkInitialization;

    unsubscribeFromSessionChanges?.();
    let previousSession = getSession();
    unsubscribeFromSessionChanges = clerk.addListener(() => {
        const activeSession = getSession();
        if (activeSession?.sessionId === previousSession?.sessionId
            && activeSession?.primaryEmailAddress === previousSession?.primaryEmailAddress) return;

        previousSession = activeSession;
        void sessionListener.invokeMethodAsync("OnClerkSessionChanged").catch(() => {});
    }, { skipInitialEmit: true });

    return getSession();
}

export function getSession() {
    const clerkSession = window.Clerk.session;
    return clerkSession?.status === "active" && clerkSession.user
        ? {
            userId: clerkSession.user.id,
            sessionId: clerkSession.id,
            primaryEmailAddress: clerkSession.user.primaryEmailAddress?.emailAddress ?? null
        }
        : null;
}

export async function getToken(expectedSessionId) {
    const clerkSession = window.Clerk.session;
    if (clerkSession?.status !== "active" || clerkSession.id !== expectedSessionId) return null;

    const clerkToken = await clerkSession.getToken();
    return getSession()?.sessionId === expectedSessionId ? clerkToken : null;
}

export async function signOut() {
    await window.Clerk.signOut();
}

export function mountSignIn(element, redirectUrl) {
    if (mountedSignInElement === element) return;

    unmountSignIn();
    try {
        window.Clerk.mountSignIn(element, {
            routing: "hash",
            forceRedirectUrl: redirectUrl,
            signUpForceRedirectUrl: redirectUrl
        });
        mountedSignInElement = element;
    } catch (error) {
        try { window.Clerk.unmountSignIn(element); } catch { }
        throw error;
    }
}

export function unmountSignIn(element = mountedSignInElement) {
    if (!element || mountedSignInElement !== element) return;

    mountedSignInElement = undefined;
    window.Clerk.unmountSignIn(element);
}

export function dispose() {
    unsubscribeFromSessionChanges?.();
    unsubscribeFromSessionChanges = undefined;
    unmountSignIn();
}

async function loadClerk(frontendApiUrl, publishableKey) {
    const origin = new URL(frontendApiUrl);
    if (origin.protocol !== "https:") throw new Error("The Clerk origin must use HTTPS.");

    if (!window.Clerk) {
        await loadScript(new URL("/npm/@clerk/ui@1/dist/ui.browser.js", origin));
        await loadScript(new URL("/npm/@clerk/clerk-js@6/dist/clerk.browser.js", origin), publishableKey);
    }
    await window.Clerk.load({ ui: { ClerkUI: window.__internal_ClerkUICtor } });
    return window.Clerk;
}

function loadScript(url, publishableKey) {
    return new Promise((resolve, reject) => {
        const script = document.createElement("script");
        script.src = url.href;
        script.crossOrigin = "anonymous";
        if (publishableKey) script.dataset.clerkPublishableKey = publishableKey;
        script.onload = resolve;
        script.onerror = () => {
            script.remove();
            reject(new Error("Could not load Clerk."));
        };
        document.head.append(script);
    });
}
